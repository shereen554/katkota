# Orders, Company parts and notifications

Business rules: Notion sections 7–11, plus the user's 2026-11-23 decisions (BUSINESS_REVIEW.md): one Order per
checkout even across Companies, Companies send their parts to **our warehouse**, the Admin ships **one** package,
each Company has its own preparation time, late parts are flagged, the Customer chooses what happens to an item
with a problem, and notifications go in-app and to WhatsApp.

Enums are names (e.g. `"Processing"`). Migration: `OrdersCheckoutFulfillment`.

## Flow

```text
Customer: POST /api/orders/checkout ─> Pending ──(Admin confirm)──> Confirmed ──(first part work)──> Processing
                                          │                                                            │
                                   Customer cancel                     every part ReceivedAtWarehouse ─┘
                                                                                 │
                                                     Admin ship ─> Shipped ─> Admin deliver ─> Delivered (COD Paid)
Company part:  Pending ─> Preparing ─> SentToWarehouse ─> ReceivedAtWarehouse (Admin)      (or Cancelled)
```

- **Order number** `ORD-000123` (SQL sequence). **Part reference** `ORD-000123-A`, `-B`, … one per Company,
  written on the package so the warehouse knows the Order and Company. Customers only see the Order number.
- **Checkout** creates one Order for the whole cart, checks and reserves stock in a serializable transaction,
  copies prices (with active discounts → `originalUnitPrice`), copies the address, creates a Cash on Delivery
  payment and deletes the cart lines. `shippingCost` is the delivery fee of the address's governorate, or 0 when
  the items total reaches the free-delivery threshold. It is fixed at checkout: later fee changes or removed items
  do not change it. An address without an active governorate cannot check out (400 `address_zone_required`).
- **Confirm** (Admin): each part gets `dueAt = confirmation + Company.preparationDays`. Companies see parts only
  after confirmation.
- **Late**: an open part (Pending/Preparing/SentToWarehouse) of a Confirmed/Processing Order past `dueAt`.
  Views show `isLate` and `lateByHours`. Every 15 minutes a background job notifies the Company's users and all
  Admins once per late part (in-app).
- **Delay reason** (Company or Admin): `OutOfStock`, `SupplierDelay`, `CarrierDelay`, `CompanyNotResponding`,
  `Other` (note required). Kept on the part and in the history.
- **Item problem** (Company or Admin): `OutOfStock`, `Damaged`, `Other` (note required). The item becomes
  `ProblemReported`, the Customer is notified (in-app + WhatsApp) and chooses **Wait** (`CustomerWaiting`) or
  **Remove** (`Removed`: totals drop; a part with no items left is cancelled; an Order with no items is cancelled).
  Without an answer the Order waits. A part with an open problem cannot be sent or received (409
  `part_has_open_problems`); the Company marks the item resolved when it is available again.
- **Ship** needs every remaining part `ReceivedAtWarehouse` (409 `parts_not_received`).
- **Cancel**: Customer while Pending; Admin before Shipped. Reserved stock of non-removed items is returned.
  A removed item's stock is not returned (the Company reported it unavailable).
- **History**: every Order/part change, delay and item event is in `history` (time, user id, note).

## Endpoints

| Who | Endpoint | Purpose |
| --- | --- | --- |
| Customer | `POST /api/orders/checkout` | `{ addressId, notes }` → 201 Order. Errors: 404 `address_not_found`, 409 `cart_empty`, `offer_unavailable`, `insufficient_stock`. |
| Customer | `GET /api/orders/checkout-preview?addressId=` | `itemsTotal`, `deliveryFee`, `total`, `governorate`, `freeDeliveryThreshold`, `isFreeDelivery`, `amountToFreeDelivery`, `canCheckout`. Changes nothing. |
| Customer | `GET /api/orders`, `GET /api/orders/{id}` | My Orders (`status`, paging). `needsDecision` = an item waits for my choice. |
| Customer | `POST /api/orders/{id}/cancel` | Only while Pending. |
| Customer | `POST /api/orders/{id}/items/{itemId}/decision` | `{ decision: "Wait" \| "Remove" }`. |
| Admin | `GET /api/admin/orders` | `status`, `late=true`, `from`, `to`, `search` (order number), paging. Shows `partsReceived` of `partsTotal`. |
| Admin | `GET /api/admin/orders/{id}` | Items, parts, address, Customer email, history. |
| Admin | `POST .../{id}/confirm`, `.../cancel {note}`, `.../ship {carrierName, trackingNumber}`, `.../deliver` | Order steps. |
| Admin | `GET /api/admin/order-parts` | `late=true` (most overdue first), `companyId`, `status`. |
| Admin | `POST /api/admin/order-parts/{partId}/receive` | Part arrived at the warehouse. |
| Admin | `PUT .../{partId}/delay`, `POST .../{partId}/items/{itemId}/problem`, `.../resolve` | Same as the Company actions. |
| Company | `GET /api/companies/{companyId}/order-parts` (`status`, `late`), `GET .../{partId}` | Own parts and items only; no Customer data. |
| Company | `PUT .../{partId}/status` | `Preparing` or `SentToWarehouse` (+ carrier, tracking to the warehouse). |
| Company | `PUT .../{partId}/delay`, `POST .../{partId}/items/{itemId}/problem`, `.../resolve` | Delay reason and item problems. |
| Any user | `GET /api/notifications` (`unreadOnly`), `GET .../unread-count`, `POST .../{id}/read`, `POST .../read-all` | In-app notifications; `message` is in the `Accept-Language` language. Poll; no real-time push. |
| Admin | `PUT /api/companies/{id}` | New field `preparationDays` (0–60, default 2). |

## WhatsApp

Customer messages use the templates `order_item_problem`, `order_shipped` and `order_cancelled`.
**Messages are not sent yet**: `LoggingWhatsAppSender` only logs them (phone masked), because the business
WhatsApp account, provider and approved templates do not exist yet. Adding a provider means implementing
`IWhatsAppSender` in Infrastructure and registering it instead; no other code changes.

## Delivery fees (regular Orders)

| Who | Endpoint | Purpose |
| --- | --- | --- |
| Anyone | `GET /api/delivery` | Active governorates `{id, name, fee}` and `freeDeliveryThreshold` (null = off). |
| Admin | `GET/POST /api/admin/delivery-zones`, `GET/PUT/DELETE .../{zoneId}` | Governorate `name` (unique), `fee` (0 or more), `isActive`. |
| Admin | `GET/PUT /api/admin/delivery-settings` | `{ freeDeliveryThreshold }`: items total for free delivery; `null` switches it off. |
| Customer | `POST/PUT /api/addresses` | New required field `deliveryZoneId` (from `GET /api/delivery`); the address returns `governorate`. |

Fee = the governorate's `fee`, or 0 when `freeDeliveryThreshold` is set and the items total reaches it. Changes apply
to new Orders only. SHEIN requests keep their own local shipping fee entered by the Admin per request.

## Concurrent changes

- **Stock (atomic conditional update):** checkout subtracts each line with one SQL `UPDATE ... SET Stock = Stock - q
  WHERE Stock >= q`. When two Customers buy the last unit at the same moment, one gets the Order and the other
  `409 insufficient_stock`; a failed line rolls back the whole checkout. No long locks (read-committed transaction).
- **Optimistic concurrency (rowversion)** on Orders, OrderItems, Company parts and SHEIN requests: when two people
  change the same record at once (e.g. the Customer cancels while the Admin confirms), the second save gets
  `409 { code: "concurrent_update" }`; reload and try again.
