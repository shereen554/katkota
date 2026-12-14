> **أرشيف — قديم ومش مطابق للكود.** المرجع الحالي للفرونت: [FRONTEND_HANDOFF.md](../../FRONTEND_HANDOFF.md).

# Frontend ↔ Backend Data Map

This covers every page in the local UI preview. I compared it with the current API and the [Notion requirements](https://app.notion.com/p/Ecommerce-Business-Product-Requirements-3dffabe142b081778460eb1506e87f13) on November 11, 2026.

**منفّذ** means an endpoint exists. **مقترح** means the fields are a proposal, not a final API contract. **منفّذ جزئيًا** means only some required endpoints exist. Preview-only pages currently use local demo data.

**Frontend → Backend** is what the page sends. **Backend → Frontend** is what it receives. Admin API requests require an admin JWT; local demo mode does not. Prices and stock belong to product variants, so cart and order items use variant IDs.

## Admin pages

| Page | Frontend → Backend | Backend → Frontend | Why | الحالة |
| --- | --- | --- | --- | --- |
| Dashboard | Reads products, categories, brands, attributes, then variants for each product. | Lists used to calculate counts. | Shows catalog totals. A summary endpoint would avoid one variant request per product. Sales reports are Phase 2. | منفّذ جزئيًا |
| Companies | `GET /api/companies`. Save `name`, `logoUrl`, `description`, `website`, `isActive`. Update/delete use the company ID in the URL. | `id`, saved fields, `createdAt`, `updatedAt`. | A brand belongs to a company. | منفّذ |
| Brands | `GET /api/brands`, optional `companyId`. Save `name`, `companyId`, `logoUrl`, `description`, `isActive`. | `id`, saved fields, creation/update dates. | `companyId` identifies the owner without repeating its name. | منفّذ |
| Categories | `GET /api/categories`, optional `search`. Save `name`, `slug`, `description`, `imageUrl`, `parentCategoryId`, `isActive`. | `id`, saved fields, creation/update dates. | `parentCategoryId` creates subcategories; `null` means a root category. Arabic-insensitive backend search exists. | منفّذ |
| Products | `GET /api/products`, optional `categoryId`, `search`. Save `name`, `slug`, `shortDescription`, `description`, `brandId`, `categoryId`, `isActive`, `isFeatured`. | `id`, saved fields, creation/update dates. | IDs link brand/category. Price and stock are on variants. `isActive` and `isFeatured` are not a complete publishing workflow. | منفّذ للإدارة |
| Attributes | `GET /api/attributes`. Save `name`, `displayName`, `isActive`. | `id` and saved fields. | Defines reusable option types such as Color and Size. | منفّذ |
| Attribute values | `GET /api/attributes/{attributeId}/values`. Save `value`, `sortOrder`; attribute ID is in the URL. | `id`, `attributeId`, `value`, `sortOrder`. | Defines Black/White under Color, for example. | منفّذ |
| Product variants | The creation form selects a product. `GET /api/products/{productId}/variants`. Save `sku`, `barcode`, `isActive`, `attributeValueIds` (price and stock are set per Company offer); the selected product ID goes in the URL. | `id`, `productId`, saved fields, `options`. Each option has `attributeId`, `attributeName`, `valueId`, `value`. | Each variant belongs to one product. Send IDs for selected values such as Black and Medium. A simple product can send `[]`. | منفّذ |
| Roles and permissions | Current page reads `GET /api/roles`. Existing assignment routes use `userId` and `roleId` in the URL. | Roles as `{id, name}`; a user's roles from `/api/users/{userId}/roles`. | Separates admin/customer access. Advanced role UI is outside documented Phase 1. | قراءة الأدوار منفّذة |
| Product images | Product ID, optional variant ID, image file/reference, display order, primary-image flag. | Image ID, display URL, association, order. | Main and variant-specific images. Upload/storage details remain open. | غير منفّذ؛ العقد مقترح |
| Publishing | Product ID and publish/unpublish action. | Publication status and readiness checks. | Keeps incomplete products out of the customer catalog. Detailed rules remain open in Notion. | غير منفّذ؛ العقد مقترح |
| SHEIN countries | `GET/POST /api/admin/shein/countries`, `PUT .../{id}`: `name`, `currencyCode`, `exchangeRate`, `isActive`. | `id`, saved fields. | Currency and current rate per SHEIN store. See SHEIN_REQUESTS.md. | منفّذ |
| SHEIN requests | `GET /api/admin/shein/requests` (`status`, `batchId`, `from`, `to`, paging); `PUT .../{id}/quote`, `.../deposit`; `POST .../deliver`, `.../fail`, `.../refund`. | Request with Customer contact/email, SHEIN price, prices, deposit, remaining, batch, `shippingShare`, failure/refund. | Separate list from Orders (Notion 15.4). | منفّذ (من غير Chat) |
| SHEIN batches | `GET/POST /api/admin/shein/batches`, `PUT .../{id}/costs`, `POST .../{id}/arrived`. | Batch, its requests and `financials` (expected vs paid, shipping per item, cost, revenue, profit). | Rate and costs entered once per batch. | منفّذ |
| Order management | `GET /api/admin/orders` (`status`, `late`, `from`, `to`, `search`); `POST .../confirm`, `.../cancel`, `.../ship`, `.../deliver`; `GET /api/admin/order-parts?late=true`; `POST /api/admin/order-parts/{id}/receive`. | Order number, Customer email, status, totals, items, saved address, Company parts with due date/late/delay, `partsReceived` of `partsTotal`, history. | Warehouse consolidation and delays. See ORDERS_API.md. | منفّذ |

## Customer pages

These pages use demo data today. Apart from authentication, the fields below are **proposed API contracts**.

| Page | Frontend → Backend | Backend → Frontend | Why | الحالة |
| --- | --- | --- | --- | --- |
| Product listing | Search, `categoryId`, `brandId`, price range, sort, `page`, `pageSize`. | Published products with main image, name, brand, category, display price, total count, pagination details. | Backend filtering/pagination supports large catalogs. Price display with multiple variants is undecided. | غير منفّذ؛ العقد مقترح |
| Product details | Product ID/slug; optional selected variant ID. | Name, description, images, variants with options, price, stock, and variant images. | Updates price, image, and availability when Color/Size changes. | غير منفّذ؛ العقد مقترح |
| Cart | Add `variantId`, `quantity`. Update cart item ID and quantity. | Items with variant ID, product name, options, SKU, quantity, current price, line total, cart total. | The same variant increases quantity; prices are checked again at checkout. | غير منفّذ؛ العقد مقترح |
| Addresses | Save recipient, contact, address details. Select `addressId`. | Customer addresses, IDs, default flag. | Checkout uses an address owned by the customer. City/governorate structure is undecided. | غير منفّذ؛ العقد مقترح |
| Checkout | `addressId`, cash-on-delivery method, confirmation of current cart. | Confirmed prices/quantities, then `orderId` and status or a stock error. | Backend verifies address/stock and saves item, price, and address snapshots. | غير منفّذ؛ العقد مقترح |
| My orders | Page number; order ID for details. | Order number, date, status, total; purchased items, saved address, original prices. | Future product edits do not change past orders. | غير منفّذ؛ العقد مقترح |
| Account and login | Register: `fullName`, `email`, `password`, `confirmPassword`. Login: `email`, `password`. Refresh: `refreshToken`. | Registration: `id`, `fullName`, `email`, `roles`. Login/refresh: `tokenType`, `accessToken`, `expiresIn`, `refreshToken`. `GET /api/auth/me` returns account/roles. | Public registration creates a customer. Access tokens can be refreshed. Password reset is missing. | منفّذ جزئيًا |

## Variant example

For a **Black / Medium** variant, the frontend sends the two value IDs in `attributeValueIds`, plus the SKU. Each Company sets price and stock on its offer. It does not send the words “Black” and “Medium” when saving. The backend resolves those IDs and returns readable names in `options` for display.

## Current gaps

1. Admin product listing returns the full array: no `page`, `pageSize`, or total count. Pagination is needed for scale.
2. Dashboard has no summary API. Loading variants separately for each product will become expensive.
3. Product images, publishing, and public catalog APIs are missing. `isActive` alone is not publication.
4. Cart, addresses, checkout, orders, and password reset are not implemented. Their screens are previews.
5. Discounts are per Company offer (new price + optional dates). Bundles and sales reports are Phase 2.
6. Creating the first admin account is not automated, although Notion lists it. Public registration does not grant admin access.

Suggested implementation order: images and publishing rules; public listing with filtering and pagination; details; cart; addresses; checkout; orders. The display-price rule, publication requirements, and address structure need decisions before those contracts are finalized.
