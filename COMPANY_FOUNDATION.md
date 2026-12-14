# Company catalog foundation

## Current workflow

1. A System Admin creates a Company with `POST /api/companies`.
2. The Admin creates its login with `POST /api/companies/{companyId}/users`. The request has `fullName`, `email`, `password`, and `confirmPassword`. The account gets the protected `Company` role and one `CompanyUsers` membership.
3. The Company logs in through the existing `POST /api/auth/login` and receives JWT/refresh tokens.
4. It uses `POST /api/companies/{companyId}/brands` with a name. If the name is new, one Brand is created and linked. If it exists, the existing Brand is linked without overwriting shared metadata. `GET` lists its Brands; `PUT /{brandId}` links an existing Brand; `DELETE /{brandId}` unlinks it. Company users cannot change global Brand metadata or other companies' links.
5. Once the Admin has created a Product and Variant, the Company sets its price and stock with `PUT /api/companies/{companyId}/products/{productId}/offers/{variantId}`. A branded Product requires the Brand to be linked to the Company; an unbranded Product does not. `GET /offers` lists its offers; `DELETE /offers/{variantId}` removes one. To find the IDs, `GET /api/companies/{companyId}/products` (added 2026-12-08) lists every non-deleted product the Company may offer (unbranded, or Brand linked to the Company) with its variants, each with this Company's own offer or `offer: null`. Filters: `search` (name or SKU), `categoryId` (with descendants), `brandId`, `hasOffer`, paging. Each product shows `isPublished`: Customers see an offer only after the Admin publishes the product (`POST /api/products/{productId}/publish`, added 2026-12-08).

The Admin can perform Company scoped operations. Other Company users and Customers receive 403. A deactivated Company cannot use Company scoped endpoints. Admin-only `GET/POST/PUT/DELETE /api/brands` remains available for global catalog management. Company creation remains Admin-only.

Variants have no price or stock of their own (the legacy fields were removed on 2026-11-23). CompanyVariantOffers is the only source for a Company's sale price and available stock. The public catalog lists active Products with active offers, showing Company name, price, stock, and Brand name when present. Cart and order APIs must use the selected Company offer; the data model enforces this and the Cart API uses it (see CART_API.md); Order APIs are not implemented yet.

## Demo data

In Development only, run the API with `--seed-demo` to apply pending migrations and create idempotent demo data. The dummy password in `appsettings.Development.json` is `DemoAa1234!` and is only used when this command is run. Override it using `DemoData__Password` if needed. A JWT signing key is still required by app startup.

For a non-demo environment, set `BootstrapAdmin__FullName`, `BootstrapAdmin__Email`, and `BootstrapAdmin__Password` as environment variables and run the API once with `--bootstrap-admin`. It applies migrations and creates the first Admin account. Re-running with the same Admin email is safe; it will not promote an existing non-Admin account. Keep these credentials out of source control.

Accounts:

| Email | Role |
| --- | --- |
| demo-admin@example.com | Admin |
| demo-north@example.com | Company, linked to Demo North Company |
| demo-south@example.com | Company, linked to Demo South Company |
| demo-customer@example.com | Customer |

Both companies share `Demo Shared Brand` and `Demo Phone` with SKU `DEMO-PHONE-128`. North has price 100 and stock 10; South has price 120 and stock 6. Re-running the seed does not reset existing demo passwords, prices, or stock.

The demo also includes unbranded `Demo Generic Charger` with SKU `DEMO-CHARGER-USB-C`. Its North offer is 25 with stock 15; its South offer is 28 with stock 7. `GET /api/storefront/products` exposes both products to customers, including Company names and a nullable Brand name.

## Business decisions and limits

The living Notion PRD still describes one Company per Brand, mandatory Product Brand, and price/stock on Variant, so it needs an explicit business update. This implementation follows the user's later direction: shared and optional Brands plus Company prices and stock. Company users may create/link Brands and set offers, while the Admin owns Company creation and the core Product/Variant catalog. Public product listing/details, the Customer Cart API and the Customer Addresses API are available; Checkout, Order, and Cash on Delivery flows remain future work. No frontend was added.

## Cart and order data model (2026-11-16)

Migration `20261116120000_CartAndOrderCompanyOffers` makes Cart and Order rows Company-offer aware:

- `CartItems.CompanyId` is required. `(CompanyId, ProductVariantId)` is a foreign key to `CompanyVariantOffers`, so a cart line always points at an existing offer. Deleting an offer cascades and removes it from carts.
- The unique cart line is `(CartId, ProductVariantId, CompanyId)`. The same Variant from two Companies is two lines; re-adding the same offer must update quantity (Notion section 7).
- Cart lines store no price. Checkout must read the live offer price and check its stock and active state.
- `OrderItems.CompanyId` (FK to Companies, restrict) and `OrderItems.CompanyName` snapshot record the seller. `UnitPrice` is the offer price at checkout. OrderItems do not reference the offer, so removing an offer never changes order history (Notion section 9).
- One Order may contain items from several Companies. Decision (2026-11-19, user): checkout creates **one** Order, not one per Company. Order-management APIs must still separate each item by its Company (`OrderItems.CompanyId`/`CompanyName`) so the Admin and each Company can see whose items they are. Shipping per Company and per-Company item status are not decided.

The migration stops with error 51002 if CartItems or OrderItems already contain rows, because those rows have no selected Company.

## Company discounts (2026-11-22)

Notion section 5. A Company discounts its own offer through the existing
`PUT /api/companies/{companyId}/products/{productId}/offers/{variantId}`; other Companies get 403 (the Admin can
act, as for all Company-scoped operations). Migration `20261122100000_CompanyOfferDiscounts` adds the columns.

| Field | Rule |
| --- | --- |
| `discountPrice` | optional; > 0, lower than `price`, at most 2 decimals (400 `invalid_discount_price`). Omitting it removes the discount, because PUT replaces the offer. |
| `discountStartsAt` | optional ISO 8601 date; omitted = starts now. Requires `discountPrice` (400 `discount_price_required`). |
| `discountEndsAt` | optional; omitted = until removed. Must be after the start (400 `invalid_discount_period`) and in the future (400 `discount_already_ended`). |

The system calculates `discountPercent` as a whole number (nearest, half away from zero, at least 1). Company
offer responses add `discountPrice`, `discountStartsAt`, `discountEndsAt`, `discountPercent`, `isDiscountActive`
and `effectivePrice`. Dates are returned in UTC.

Storefront offers: `price` is what the Customer pays now; `originalPrice`, `discountPercent` and
`discountEndsAt` are set only during an active discount. Each product adds `startingPrice` (lowest price among
its visible offers, "starts from"), `startingOriginalPrice` and `startingDiscountPercent` for that offer.
Cart lines use the discounted price (see CART_API.md). Checkout is not implemented yet; it must snapshot the
price that is active at checkout.

## Storefront filters (2026-11-22)

`GET /api/storefront/products` accepts optional `companyId`, `brandId` and `categoryId` (Notion section 5):

- `companyId`: products with an active offer from that active Company. The response still lists all Companies' offers.
- `brandId`: products of that Brand.
- `categoryId`: products in that Category and every Category below it.
- Several filters must all match. Unknown IDs return an empty list; zero or negative IDs return 400 `invalid_filter`.

## Schema cleanup, shipments and status history (2026-11-23)

Migration `20261123090030_SchemaCleanupShipmentsHistory`:

- Removed duplicated columns: `ProductVariants.Price`, `StockQuantity`, `OldPrice` (Company offers and discounts
  hold this data) and `Orders.Discount` (derived from items' `OriginalUnitPrice - UnitPrice`).
- Removed the direct `CartItems -> ProductVariants` foreign key; a cart line reaches its Variant through its
  required Company offer `(CompanyId, ProductVariantId)`. A Variant without any offer cannot be added to a cart.
- Carts and cart lines are now deleted for real (not soft-deleted); old soft-deleted rows are removed. Orders,
  including `OrderNumber`, keep their own snapshot and are not affected.
- `OrderItems.OriginalUnitPrice`: price before the Company discount (null without discount). The discount
  percentage is calculated, not stored.
- `Shipments`: one per Company per Order (`OrderId`, `CompanyId` unique), with `Status`, `CarrierName`,
  `TrackingNumber`, `HandedToCarrierAt`, `DeliveredAt`. Statuses: Pending, Preparing, HandedToCarrier, Delivered,
  Returned, Cancelled (implementation proposal; adjust when Orders are implemented).
- `OrderStatusHistory`: each row is either an Order status change or a Shipment status change, with
  `ChangedByUserId`, `Note` and `CreatedAt` (when it changed).

No Order, Shipment or history endpoints exist yet; they come with Checkout/Orders. A user may belong to more than
one Company (user decision 2026-11-23); `CompanyUsers` intentionally has no unique `UserId`.
