# Business alignment review — 2026-09-18

Source: [Ecommerce Business & Product Requirements](https://app.notion.com/p/Ecommerce-Business-Product-Requirements-3dffabe142b081778460eb1506e87f13).
Reviewed version: page last edited 2026-09-18T13:34:40.211Z.
Scope: compare existing backend work with the supplied business document; no business behavior changed by this review.

## Aligned / already implemented

- Registration assigns Customer on the server (sections 3 and 6).
- Admin-protected catalog management and role-management APIs.
- Category CRUD and multilevel parent/child relationships (section 5).
- Product CRUD assigns one Brand and one Category using their IDs (section 5).
- Product prices and stock belong to ProductVariant, not Product.
- Future requests for these same CRUD/assignment operations should extend the existing controllers rather than duplicate them.

## Differences and incomplete requirements

1. **Authentication format:** section 12 explicitly lists JWT authentication. Current DependencyInjection configures Identity AddBearerToken, which issues opaque protected tokens, not JWT. This is a concrete implementation difference, not an equivalent name for JWT.
2. **Role management scope:** section 6 defers advanced role management/assignment from phase one. RolesController implements it because the user explicitly requested it. Treat it as an authorized scope extension; do not remove it automatically.
3. **Initial Admin:** RoleSeeder creates Admin/Customer roles but does not provision an initial administrator account, required by sections 6 and 12. Test-only admin fixtures are removed and are not production provisioning. This does not establish whether an operator has independently provisioned a real admin in the database.
4. **Variants and publishing:** sections 3–5 require at least one variant per product and a prepare-then-publish flow. Product CRUD currently permits products without variants and defaults IsActive to true, with no publish-readiness checks. There is no public storefront API yet, so this does not mean an incomplete product is currently exposed publicly. The documented flow creates Product before Variant; clarify draft versus published invariants when implementing publishing. Section 14 leaves detailed publish rules open.
5. **Missing APIs:** Dynamic Attributes, ProductVariant and Images management are not implemented in the current controller set. Entities existing in the database are not equivalent to complete management APIs. Public catalog, cart, addresses, checkout, orders and payments are also future work.
6. **Delivery order:** Company and Brand management now provide the prerequisite APIs for creating a Product with BrandId, although the implementation order differed from section 12 of the PRD.

## Additional user requirements / implementation assumptions

- API-only scope is the user's explicit instruction; do not interpret references to pages/dashboards as permission to create frontend code.
- Arabic/English API messages were requested by the user but are not specified in this PRD. Product/category names and descriptions currently have single stored values; bilingual catalog content would need a separate data-design decision.
- Soft deletion, dependency deletion restrictions, protecting built-in roles, and last-active-admin protection are current implementation choices, not detailed PRD acceptance criteria.
- No duplicate implementation was identified in the reviewed CRUD controllers. Overlap between user requests and the PRD is expected requirements coverage, not a reason to implement the feature twice.

## Future change workflow

### Implementation update after this review

Brand CRUD has now been implemented in BrandsController and verified against
Notion sections 3–5. It supports CompanyId assignment/filtering and current-Admin
authorization. The earlier missing-Brand-API finding is resolved.
See BRANDS_API.md for contracts and validation behavior.

Company CRUD is now implemented in CompaniesController, completing the missing
Company-management API prerequisite for Brands. Existing findings about JWT,
initial Admin, variants, and publishing remain open. See COMPANIES_API.md.

### Update 2026-11-16: Cart/Order follow Company offers

Following the user's Company-offer pricing decision, CartItem now references the
selected CompanyVariantOffer and OrderItem stores CompanyId plus a CompanyName
snapshot. This keeps Notion sections 7 and 9 (Variant-based lines, quantity merge,
historical snapshot) but extends them with the Company dimension that the
Notion page does not yet describe. The Notion page still needs a business update
for shared Brands, optional Product Brand, Company prices/stock and Company accounts.
The Customer Cart API (`/api/cart`) is now implemented; see CART_API.md. It also rejects quantities above
current offer stock at add/update time, which is stricter than the Notion rule (final check before order).
The Customer Addresses API (`/api/addresses`) is now implemented per Notion section 8; see ADDRESSES_API.md.
Default-address rules there are implementation choices. Checkout and Order APIs are still not implemented.
See COMPANY_FOUNDATION.md.

### Update 2026-11-18: SHEIN Requests proposed (not implemented)

The user requested a separate "SHEIN Requests" feature outside the MVP: Customers submit a SHEIN link,
images, size/color/quantity and contact details; only the Admin prices them; a per-request chat carries
the quote; Admins group confirmed requests into SHEIN purchase batches with order and arrival dates.
It is a separate list from Cart/Orders. The section text is in NOTION_DRAFT_CUSTOM_REQUESTS.md, and the
user is adding it to Notion as section 15 themselves. The user added it to Notion as section 15 (verified 2026-11-18).
Later decisions (2026-11-18, not yet in Notion): SHEIN requests require a deposit; the Admin records the
required deposit, the paid deposit and the remaining amount per request, and a request joins a SHEIN batch
only after its deposit is paid. Every order (SHEIN and regular) gets its own Customer–Admin chat, which
overlaps Notion section 2's future-scope Support actor. Open questions: partial batch arrivals, deposit
calculation, deposit refunds, SHEIN terms/customs.
Because the deposit calculation is undecided, it is a fixed setting (`SheinRequests:Deposit`): `Manual` (Admin
enters the amount, the current default) or `Percentage` with a fixed percentage. Only this setting and its
calculation (`SheinDepositPolicy`) exist so far; see SHEIN_REQUESTS.md. No SHEIN request endpoints or tables yet.

### Update 2026-11-19: multi-Company orders (decision, not implemented)

Notion re-read 2026-11-19 (sections 7–11). Since the review, JWT authentication and `--bootstrap-admin`
provisioning were implemented, so findings 1 and 3 above are resolved. Still open: Images API, publish flow,
Checkout, Orders, Payment (COD), SHEIN requests.

User decision: a cart with offers from several Companies checks out as **one** Order (Notion section 9 keeps
one Order with many OrderItems). Order dashboards must separate each OrderItem by its Company. Notion does
not describe Companies on orders, and a Company-facing order view overlaps "Seller Dashboard" in Notion
section 11 (not in MVP); this is a user-directed extension and the Notion page still needs that update.
Open: per-Company item status/shipping.

### Update 2026-11-19: user decisions (not implemented, not yet in Notion)

- A Company sees only its own OrderItems and the data needed from it; no Customer address or phone.
- SHEIN: when a request's item does not arrive in its batch, or the batch has a problem, the Customer's paid
  deposit is refunded in full. The request gets a dedicated failure status and the refund is tracked, so
  losses and profit can be calculated. This answers part of Notion 15.7 (partial arrivals, deposit refunds).
  Exact statuses and cost fields are proposals until the user confirms them.
- Storefront product filters by Company, Brand and Category, each optional and independent. Not in Notion
  and not implemented (`GET /api/storefront/products` only pages today). Admin `GET /api/products` already
  filters by Category; extend the existing endpoints, do not add new ones.
- Notion text for these is drafted in NOTION_PENDING_UPDATES.md.

### Update 2026-11-19 (later): more user decisions (not implemented, not yet in Notion)

- Category filter includes the selected Category's descendants. Brand is a separate filter, not a
  sub-Category (e.g. Category "Mobiles", Brands "Samsung", "iPhone").
- Out-of-stock products stay visible as "unavailable" for a configurable period (setting chosen by the
  user), then are hidden. Answers Notion section 14. Needs the time stock reached zero.
- Storefront listing shows "starts from" the lowest active Company offer price. Answers Notion section 14.
- SHEIN: record the amount actually paid to SHEIN per request, for profit/loss.
- Orders keep a status history (time, who, note).
- Shipping is per Company: the carrier may collect items from the Company, not from us. Each Company's
  part of an Order gets its own shipment with carrier name and tracking number, linked to the Order (and so
  to the Customer). The Company may update its own shipment status (e.g. handed to carrier). This answers
  "per-Company status/shipping" above; the overall Order status rules (derived vs. Admin-set) are open.

### Update 2026-11-22: Notion verified

The user added the 2026-11-19 decisions to Notion (sections 5, 9, 14, 15); verified on the live page.
Notion now also says the listing shows a base (old) price next to an active Offer price. That conflicts
with the code's meaning of Offer (a Company's selling price) and with section 11 (no promotions in MVP);
clarify before implementing listing prices. Remaining gaps are listed in NOTION_PENDING_UPDATES.md.

Clarified by the user (2026-11-22): "Offer" in that text means a **discount**. A Variant can be sold by
several Companies at different prices (already implemented as CompanyVariantOffer.Price). Each Company's
offer for a Variant may also carry a discount; the storefront shows the old price, the new price and the
discount percentage. This is a scope extension: Notion section 11 excludes "Coupons / advanced promotions";
a simple per-offer discount is not a coupon, but Notion should say so explicitly. Not implemented: the
offer has only `Price`, no discount fields. Decided: the Company that owns the offer sets its discount
(through the existing Company offer endpoints, which the Admin can also use, as for all Company-scoped
operations). Decided: the Company enters the new (discounted) price; the system calculates the discount
percentage. The discount has optional start/end dates: with an end date it stops automatically; without
dates it stays until the Company removes it. Validation (implementation choice): the discounted price must
be greater than 0 and less than the base price, and the end date must be after the start date.

Read the relevant source sections and inspect existing endpoints first. Report overlap, concrete contradictions, and out-of-scope additions before implementing the affected business behavior. Use the user's explicit direction to resolve scope. The source asks for business decisions to be reflected there first; do not silently edit that shared document or invent decisions for the open questions in section 14.

### Update 2026-11-22: discounts and storefront filters implemented

Company discounts (optional new price + optional dates, percentage calculated) and storefront Company/Brand/
Category filters with "starts from" pricing are implemented; see COMPANY_FOUNDATION.md. Swagger now describes
the storefront, Company offer and cart endpoints and their price/discount fields. Not yet implemented from
the same Notion text: out-of-stock visibility period, publish rules, images, checkout and orders.

### Update 2026-11-23: database review and cleanup

User decisions: remove columns that duplicate the same data; delete cart rows for real (order numbers and order
snapshots are kept); a user may belong to several Companies; a product may have several images. Implemented in
migration `SchemaCleanupShipmentsHistory` (see COMPANY_FOUNDATION.md): removed Variant Price/StockQuantity/OldPrice
and Orders.Discount, removed the duplicate CartItems -> ProductVariants FK, added OrderItems.OriginalUnitPrice,
Shipments and OrderStatusHistory tables (no endpoints yet). Brands.NormalizedName needs no change: it is a
persisted computed column from the required Name, so it is never null. Open: whether to enforce one main image
per product and that a variant image belongs to the same product.

### Update 2026-11-23: SHEIN shipping, currency and costs (decision, not implemented)

User decisions, aimed at keeping data entry light for the Admin:
- Per request, the Admin enters only the Customer price and the deposit (as already planned).
- International shipping, the currency, the exchange rate and the SHEIN country are entered **once per SHEIN
  batch**: the Admin selects the requests ordered now and records the batch's total shipping cost, not a value
  next to each request.
- Local delivery is per order: each request delivered to a Customer has its own local shipping cost.
- The batch shipping cost is used to calculate profit/loss.
Answered by the user (2026-11-23):
- The amount paid to SHEIN is recorded as **one total per batch** (in the batch currency), replacing the
  2026-11-19 decision to record it per request. Profit/loss is therefore exact per batch.
- Batch shipping is split **equally per item** across the batch's requests (a request's share = total shipping /
  items in the batch x its quantity), so each request shows its shipping share.
- Local shipping is **paid by the Customer**: it is added to what the Customer pays for that request.
Batch profit = Customer item prices (requests that did not fail) - (SHEIN total + batch shipping) x exchange
rate; local shipping is passed through to the local carrier and not counted. Not yet in Notion; text drafted in NOTION_PENDING_UPDATES.md.
Later the same day: the Admin also records each request's **item price on SHEIN** (in the SHEIN currency), to
check that the Customer price is higher than the SHEIN price converted at the exchange rate, and to compare the
sum of item prices with the batch total actually paid.
Answered by the user (2026-11-23):
- The Admin manages SHEIN countries, their currency and the current exchange rate dynamically (through the API,
  not a fixed setting).
- Each request (the whole request, not each item) is for one SHEIN country, so its currency is known.
- A batch contains requests from one country only. The batch stores its currency and the exchange rate used for
  the whole batch (a snapshot; later rate changes do not alter it). It defaults to the current rate.
- The quote is **rejected** unless the Customer price is greater than the SHEIN item price x the current rate.

### Update 2026-11-23: SHEIN requests implemented

Notion section 15 re-read on 2026-11-23. Implemented (see SHEIN_REQUESTS.md, migration `SheinRequestsAndBatches`):
countries with currency and exchange rate (Admin-managed), Customer requests, Admin quote with the price-below-cost
block, accept (address copied) / reject / cancel, deposit recording, batches from one country with rate and costs
entered once, arrival, delivery, failure with reason and deposit refund tracking, and batch profit/loss.
Differences from Notion: Notion 15.6 still says the amount paid to SHEIN is recorded per request (replaced by the
batch total, user decision); Notion's Quoted "final price including shipping" is split here into unit price plus
local shipping. Implementation choices: images are https links (no upload API yet); a Customer cannot cancel after
a deposit is recorded, because a refund on cancellation is not decided. Not implemented: chat (Notion 15.5).

### Update 2026-11-23: multi-Company order consolidation (decision, not implemented)

User decision: Companies send their part of an Order to **our warehouse**; the Admin consolidates all parts and
ships **one** package to the Customer. So an Order has an inbound part per Company (its items, a sub-reference such as
ORD-000123-A for the package label, and the carrier/tracking from the Company to the warehouse) and one outbound
delivery to the Customer. The 2026-11-19 decision (per-Company shipment with carrier and tracking, Company updates
its own status) now describes the inbound leg only. Proposed (not confirmed): per-Company due date and automatic
"late" flag, delay reasons from a fixed list recorded in OrderStatusHistory, a late list for the Admin, and an
Order status such as "Consolidating: 2 of 3 received". Open: preparation time (one setting or per Company), who
records the delay reason, what to do when a Company is very late or out of stock, the same for SHEIN batches.
Existing `Shipments` table (one per Company per Order) fits the inbound leg; the outbound delivery is not modelled yet.
Answered by the user (2026-11-23):
- Each Company has its own preparation time (not one global setting).
- The system shows the Admin which Order parts are late, and sends each Company the list of its late Orders.
- The Admin can notify the Customer that an item is out of stock or has a specific problem.
- SHEIN is handled differently: no late tracking for SHEIN batches.
Open: notification channel (in-app list polled by the frontend vs. email/SMS/WhatsApp — no notification
infrastructure exists, and Notion has no notification requirement for regular orders); what happens to the item
after the Customer is notified (wait, remove it, or let the Customer choose).
Answered by the user (2026-11-23, later): notifications go both in-app (a list the frontend reads) and through an
external channel; when an item is out of stock or has a problem, the **Customer chooses** to wait or to remove the
item from the Order (the total is reduced). Open: which external channel/provider (email, SMS, WhatsApp) and what
happens if the Customer does not answer.
Answered (2026-11-23): the external channel is **WhatsApp**; if the Customer does not answer, the Order **waits**
(the item stays). WhatsApp needs a WhatsApp Business account and approved message templates owned by the business;
until those exist, the code should send through a replaceable adapter (logging in development).

### Update 2026-11-23: Checkout and Orders implemented

Notion sections 6–11 re-read on 2026-11-23. Implemented (ORDERS_API.md, migration `OrdersCheckoutFulfillment`):
checkout to one Cash on Delivery Order per cart with one part per Company (reference ORD-000123-A), Admin
confirm/cancel/ship/deliver, Company part view (own items, no Customer data) with Preparing/SentToWarehouse, warehouse
receiving, per-Company preparation days, late flag and late lists, delay reasons, item problems with the Customer's
Wait/Remove choice, status history, in-app notifications (Customer, Company, Admin) and a background late check.
Differences from Notion: section 9 says the carrier collects directly from the Company; the user's decision is
warehouse consolidation (Company → warehouse → one package). Notifications, delay tracking and the item choice are
not in Notion. Implementation choices: Companies see parts only after the Admin confirms; the delay reason can be
recorded by the Company or the Admin (not answered by the user); a removed item's stock is not returned; WhatsApp
messages are only logged until a provider account exists; `shippingCost` is 0 because a delivery fee for regular
orders is not decided. Not implemented: chat per Order (Notion section 9).

### Update 2026-11-23: current user's Companies

`GET /api/auth/me` now also returns `companies` (id, name, isActive) so a Company user's frontend knows which
`companyId` to use. This extends the existing endpoint (additive field) instead of adding a new one.

### Update 2026-11-23: delivery fees for regular Orders (implemented)

User decisions: the fee depends on the governorate and is managed by the Admin through endpoints; free delivery
above an amount is an option the Admin can set or switch off. Implemented: delivery zones (governorates) with fees,
a single free-delivery threshold setting, a required governorate on addresses, the fee copied into the Order at
checkout, and a checkout preview. Not in Notion. Implementation choices: the fee is fixed at checkout (removing an
item later does not change it); addresses saved before this change must pick a governorate before checkout; SHEIN
local shipping stays a per-request amount entered by the Admin.

### Update 2026-11-24: order chat implemented

Implements the Customer–Admin chat of Notion sections 9 and 15.5 (see CHAT_API.md, migration `OrderChat`).
User decisions: image links only (no upload); conversations stay open, with Admin close/reopen prepared for later
use; WhatsApp on Admin replies left open, so it is a setting that is off by default. Implementation choices:
notifications once per turn instead of per message; Admin read state shared by all Admins; SHEIN quotes are posted
into the chat as quote cards answered with the existing accept/reject endpoints; Companies are not in the chat.
User decision (2026-11-24): no WhatsApp message on Admin chat replies; Customers get the in-app notification only.
`Chat:WhatsAppOnAdminReply` stays `false`.

### Update 2026-11-24: security and performance fixes (first batch)

From the security/performance scan, with the user's approval: chat unread counters on conversations; optimistic
concurrency (rowversion) on Orders, OrderItems, parts and SHEIN requests (409 `concurrent_update`); atomic stock
reservation at checkout instead of serializable locks; request limits managed by the Admin through
`/api/admin/security/rate-limits` (user decision: dynamic, defaults 5 failed logins / 15 min block, 5 registrations
per hour, 20 chat messages per minute, 30 refreshes per minute). Identity lockout raised to 20 failures / 15 minutes
as a safety net (implementation choice). Remaining scan items (CORS, HSTS, logging, indexes, caching, authorization
round trips, SHEIN list loading, notification retention, Company brand linking question) are not done yet.
Migration `ConcurrencyCountersRateLimits`.

### Update 2026-11-24: one error format

Requested by the user so the frontend can read every error the same way. All 4xx/5xx responses now return
`{code, message, traceId, errors[{field, message}], retryAfterSeconds?}` (see ERRORS_API.md, which lists all codes):
validation errors with camelCase field names, localized messages for wrong types and unknown enum values (with the
allowed values), and the same shape for 401/403/404/405/415/429/500 (previously empty bodies or ProblemDetails).
Breaking for the frontend: validation errors are no longer ValidationProblemDetails (`errors` was an object keyed by
field, now a list). Descriptions on Company/Brand/Category/Product requests are limited to 4000 characters.
User decision (2026-11-24): English is the default language for API messages; Arabic only with `Accept-Language: ar`.

### Update 2026-12-13: out-of-stock visibility implemented

Implements the 2026-11-19 decision (Notion section 14; the Notion page was not re-read in this session). Each Company
offer records `OutOfStockSince` (set when its stock reaches zero through the offer endpoint or checkout, cleared when
stock returns, for example on order cancellation). A product whose visible offers all have zero stock stays on the
storefront with `isAvailable: false` for `Storefront:OutOfStockVisibleDays` (default 7, `0` hides it at once), then
disappears from the listing, search, category/brand counts and details (404). Migration `OfferOutOfStockSince`.
Implementation choices: the period is an app setting, not an Admin endpoint; the default of 7 days is not a user
decision; offers already at zero when the migration runs start their period at migration time; "starts from" still
uses the lowest price among visible offers, including out-of-stock ones; unavailable products are not sorted last.
CORS stays open to every origin until production (user decision 2026-12-13).

### Update 2026-12-13: performance at larger data volumes

User priority: performance as data grows. Measured on a scratch database with 100k products, 400k offers, 500k Orders,
1M OrderItems, 2M notifications, 100k SHEIN requests and 1M chat messages (median of 5 calls, same machine):
storefront price filter 8.4 s -> 31 ms, storefront list 0.5-1.5 s -> 20-40 ms, search 2.3 s -> 92 ms, Admin Orders
434 -> 32 ms, Admin order parts 994 -> 30 ms, late parts 656 -> 12 ms, Admin Order search 471 -> 184 ms, Admin SHEIN
list 132-175 -> 103 ms, Admin products 31 MB -> 6 KB per page. Changes:
- Migration `ListIndexes`: list indexes for Orders (Customer, status, all; newest first), Shipments (all, per Company,
  open parts by due date), Notifications (newest first) and Products (Admin name order).
- The storefront list, filters, counts and brands use an in-memory listing rebuilt in the background at most once a
  minute (like the search index, which now also rebuilds in the background). Implementation choice: which products
  appear, their order and X-Total-Count can lag catalog changes by about a minute; product cards are still read live.
- Breaking for the frontend: `GET /api/products` (Admin) is paginated (page, pageSize, X-Total-Count).
- Admin SHEIN list reads each batch's item total with one grouped query instead of loading every batch request.
Not changed: Admin user search (about 600 ms at 50k users) scans because FullName is nvarchar(max) with no length
limit; indexing it needs a name length rule. Notification retention is not implemented (needs the number of days).
Creating the indexes took about 20 seconds on the 500k-order copy; on a large live database run it off-peak.

### Update 2026-12-13: one search rule for every list, and a name length limit

User request: every list with a search must ignore letter differences. All of them (storefront, Admin categories and
products, Company products, Admin users, Admin Orders, Admin conversations) now use the storefront rule: case, Arabic
diacritics and tatweel ignored; أ إ آ ٱ = ا, ى ئ ی = ي, ة = ه, ؤ = و, ک = ك; Arabic and Persian digits = 0-9.
Implementation choice: several words match in any order (each word must appear). Users gain a stored, normalized
`SearchName` (name + email, computed by the database); existing Product/Category search names are refilled with the
fuller rule. Search columns use a binary collation (both sides are normalized), which made search much faster.
User full names are limited to 150 characters in the database, matching the limit the API already enforced on
registration and Company accounts (the user asked for a limit; 150 kept the existing API rule). Names already longer
are trimmed to 150 by migration `UnifiedSearch`. Measured on 50k users / 100k products: Admin user search
620 ms -> 50-100 ms, Admin product search 64-128 ms.
