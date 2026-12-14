# SHEIN Requests

Business rules: Notion section 15, plus the user's 2026-11-23 decisions on countries, currencies and batch
costs (BUSINESS_REVIEW.md). Implemented: countries/rates, requests, quotes, deposits, batches, delivery,
failure and refund. **Not implemented yet:** the per-request chat (Notion 15.5) and image upload (requests take
image links).

Enums are sent and received as names (e.g. `"Quoted"`). Money has at most 2 decimals; exchange rates up to 6.

## Flow

```text
Customer submits ──> Admin quotes ──> Customer accepts (Confirmed) ──> Admin records deposit
   Submitted            Quoted          or rejects (Rejected)
                                                                           │
Admin creates batch (requests from one country) ──> OrderedFromShein ──> batch arrived ──> Arrived
                                                                                             │
                                                              Admin: deliver ──> Delivered   │
                                                              Admin: fail ──> Failed (refund Pending ──> Refunded)
```

Cancel (Customer): only while Submitted, Quoted or Confirmed **and before a deposit is recorded**. Whether a
paid deposit is refunded on cancellation is not decided, so that case is blocked (409 `deposit_paid`).

## Countries and exchange rates

| Endpoint | Who | Notes |
| --- | --- | --- |
| `GET /api/shein/countries` | anyone | Active countries: `id`, `name`, `currencyCode` (no rate). |
| `GET /api/admin/shein/countries`, `GET .../{id}` | Admin | Includes `exchangeRate` and `isActive`. |
| `POST /api/admin/shein/countries` | Admin | `name` (unique), `currencyCode` (3 letters), `exchangeRate` (local currency for 1 unit), `isActive`. |
| `PUT /api/admin/shein/countries/{id}` | Admin | Update the rate whenever it changes. Affects new quotes and new batches only. |

## Customer requests — `/api/shein/requests` (Customer)

| Endpoint | Notes |
| --- | --- |
| `POST` | `countryId`, `productUrl` (https), `imageUrls` (1–5 https links), `size`, `color`, `quantity` (1–1000), `notes`, `contactName`, `contactPhone`. |
| `GET` | Mine, newest first. `status`, `page`, `pageSize`. |
| `GET /{id}` | One of mine. |
| `POST /{id}/accept` | `{ addressId }` from my saved addresses; copied into the request. Only while Quoted and before `quoteExpiresAt`. |
| `POST /{id}/reject` | Only while Quoted. |
| `POST /{id}/cancel` | See the cancel rule above. |

The Customer sees `unitPrice`, `itemsTotal`, `localShippingFee`, `total`, `depositRequired`, `depositPaid`,
`remaining`, never the SHEIN price, the exchange rate or batch costs.

## Admin requests — `/api/admin/shein/requests` (Admin)

| Endpoint | Notes |
| --- | --- |
| `GET` | Filters: `status`, `batchId`, `from`/`to` (created date, `to` exclusive), `page`, `pageSize`. |
| `GET /{id}` | Everything, including `customerEmail`, `sheinUnitPrice`, `quoteExchangeRate`, `shippingShare`. |
| `PUT /{id}/quote` | `sheinUnitPrice` (one item, country currency), `unitPrice` (one item, local), `localShippingFee` (paid by the Customer), `deposit`, `quoteExpiresAt`. Allowed while Submitted or Quoted. |
| `PUT /{id}/deposit` | `amount`, `paidAt`, `paymentMethod`, `note`. Allowed while Confirmed. |
| `POST /{id}/deliver` | Arrived → Delivered. |
| `POST /{id}/fail` | `reason`: `NotArrived`, `WrongOrDamaged`, `BatchProblem`; `note`. From OrderedFromShein or Arrived. A paid deposit gets `refundStatus: Pending`. |
| `POST /{id}/refund` | `refundedAt`, `note`. Pending → Refunded. |

**Quote rules**

- `total = unitPrice × quantity + localShippingFee`; `remaining = total − depositPaid`.
- `unitPrice` must be **greater than** `sheinUnitPrice × the country's current exchange rate`, otherwise 400
  `price_below_cost` (blocked, user decision). That rate is kept on the request as `quoteExchangeRate`.
- The deposit follows the deposit setting below, calculated from `total`.

## Batches — `/api/admin/shein/batches` (Admin)

| Endpoint | Notes |
| --- | --- |
| `POST` | `requestIds`, `orderedAt`, `sheinOrderNumber`, `notes`, `exchangeRate` (defaults to the country's current rate), `totalPaidToShein`, `totalShipping` (both in the batch currency, may be entered later). Every request must be Confirmed, deposit paid in full, not in a batch, and from **one** country. All become OrderedFromShein. |
| `GET`, `GET /{id}` | Batch with `financials`; `GET /{id}` also returns its requests. |
| `PUT /{id}/costs` | Replace `exchangeRate`, `totalPaidToShein`, `totalShipping`, `sheinOrderNumber`, `notes`. |
| `POST /{id}/arrived` | `arrivedAt`. OrderedFromShein requests become Arrived. Only once. |

The batch keeps its own currency and rate: changing the country rate later does not change it.

**`financials`** (batch currency unless noted)

| Field | Meaning |
| --- | --- |
| `itemCount` | Sum of quantities in the batch. |
| `expectedSheinTotal` | Sum of `sheinUnitPrice × quantity` from the quotes. |
| `totalPaidToShein`, `paidDifference` | What was actually paid, and paid − expected (shows price changes or extra fees). |
| `totalShipping`, `shippingPerItem` | Shipping split equally per item. Each request shows `shippingShare = shippingPerItem × quantity`. |
| `costLocal` (local) | `(totalPaidToShein + totalShipping) × exchangeRate`; null until both are entered. |
| `revenue` (local) | `unitPrice × quantity` of requests that did not fail (a failed request's deposit is refunded). |
| `localShippingCollected` (local) | Local shipping paid by Customers; passed to the local carrier, so not counted as profit. |
| `profit` (local) | `revenue − costLocal`. |

## Deposit setting

How the deposit is decided is still under discussion, so it is a fixed setting in `appsettings.json`.
The API reads it once at startup and refuses to start if it is invalid. Changing it needs an API restart.

Admin enters the amount with each quote (current default):

```json
"SheinRequests": { "Deposit": { "Mode": "Manual" } }
```

The system calculates a fixed percentage of the final price:

```json
"SheinRequests": { "Deposit": { "Mode": "Percentage", "Percentage": 30 } }
```

It can also be set with environment variables: `SheinRequests__Deposit__Mode`, `SheinRequests__Deposit__Percentage`.

| Mode | Admin amount | Result |
| --- | --- | --- |
| Manual | required, > 0, not above the final price, at most 2 decimals | that amount |
| Manual | missing | 400 `deposit_required` |
| Percentage | must not be sent | price × percentage, rounded to 2 decimals (half away from zero), at least 0.01 |
| Percentage | sent | 400 `deposit_is_calculated` |
| any | final price ≤ 0 | 400 `invalid_price` |

Percentage must be greater than 0 and at most 100. `Percentage` is rejected when Mode is `Manual`, so a
leftover value can't be mistaken for an active rule. The quote stores the required deposit, so changing the
setting later does not change requests that were already quoted.

## Database

Migration `SheinRequestsAndBatches`: tables `SheinCountries`, `SheinRequests` (with the copied delivery address
columns), `SheinRequestImages`, `SheinBatches`.

## Open questions

- Refund of a paid deposit when the Customer cancels before the batch (currently blocked).
- Chat per request (Notion 15.5) and image upload.
- International shipping is assumed to be paid in the batch currency; if it is paid in local currency, a
  separate field is needed.
