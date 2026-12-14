# Ecommerce.MVP

## Frontend integration guide

Swagger UI is available in **Development** at `/swagger` with English descriptions
for the implemented endpoints, request examples, response schemas, and Bearer authorization.
The API's validation and business error messages still support Arabic and English
through `Accept-Language: ar` or `en`.

Failed API requests (HTTP 4xx/5xx) are recorded in daily JSON Lines files under
`src/Ecommerce.API/logs/api-YYYY-MM-DD.jsonl` (UTC date). Each entry includes the
status, method, path, trace ID, and a safe reason for common 401 cases. Unhandled
exceptions include their stack trace. Find the matching entry using the
`X-Trace-Id` response header. Request bodies, passwords, and access tokens are
not written to the request failure entries. The same new entries are also written
to `api-YYYY-MM-DD.html` in that directory; open it directly to see Critical
events, including HTTP 5xx and unhandled exceptions, highlighted in red. The logs
directory is ignored by Git.
Run locally on port 5188 with:

Set a stable JWT signing key outside source control before starting the API. Generate
one with `Convert.ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`
in PowerShell and store the result in a secret manager as `Jwt:SigningKey`. For a
local shell session, set `$env:Jwt__SigningKey` to that value. Use the same key on
all API instances and keep it across restarts. Changing it invalidates existing
access tokens. Login returns a 15-minute JWT and a rotating, single-use refresh
token valid for seven days; a new login invalidates the previous refresh token
for that account. Existing opaque access and refresh tokens must be replaced by
logging in again after this change.

```powershell
dotnet run --project src/Ecommerce.API --no-launch-profile --urls http://localhost:5188 -- --environment Development
```

Open `http://localhost:5188/swagger`. Use login, then paste only the accessToken
into **Authorize**. API endpoints keep their existing authorization requirements.
OpenAPI JSON remains at `/openapi/v1.json`. Swagger and OpenAPI are disabled outside
Development. The standard `https` launch profile already uses Development on port 7148.

**Frontend team: use [FRONTEND_HANDOFF.md](FRONTEND_HANDOFF.md)** (Arabic; PDF copy: `FRONTEND_HANDOFF.pdf`).
It is the single frontend reference: the project idea, every current endpoint by role, request bodies, field
rules, all error codes, and which endpoints depend on which. Older frontend guides that no longer match the code
are kept in `docs/archive/` for history only. The `*_API.md` files are backend references.

See [COMPANY_FOUNDATION.md](COMPANY_FOUNDATION.md) for Company accounts, shared
Brands, Company-specific Variant offers, the Development demo seed command, and
the one-time initial Admin bootstrap command.

Starter backend for the agreed e-commerce MVP.

Company, Brand, Category, and Product use SQL Server-generated integer IDs.
Their related foreign keys use integers too; User, Role, ProductVariant, and
ProductImage keep GUID IDs. Existing installations must apply the
`20260918203000_CatalogIntegerIds` EF migration before using this version.
The migration maps existing catalog relationships to the new IDs. API clients
must replace previously stored catalog GUIDs with the returned integer IDs.

Arabic name search on the existing Admin category and product lists requires the
`20261110090000_ArabicCatalogSearch` migration. It backfills normalized search
names for existing rows. Use `GET /api/categories?search=الكترونيات` or
`GET /api/products?search=اورا` after applying it. Search ignores Alef variants,
Arabic diacritics, tatweel, and the distinction between `ى` and `ي`. The
public customer product listing is available at `/api/storefront/products`.

The `20261208105106_ProductPublishImagesSearch` migration adds product publishing
(`IsPublished`, `PublishedAt`), image alt text and a one-main-image rule. It publishes
every product that was active before it, so the storefront keeps showing them; new
products start unpublished until `POST /api/products/{id}/publish`. Storefront smart
search (typos, Arabic spelling variants, wrong keyboard layout, `X-Did-You-Mean`) uses
an in-memory index refreshed every minute. Password reset emails are written to the
log by `LoggingEmailSender` until an email provider is connected
(`Email:LogMessageValues` shows the code, Development only). Frontend details are in
`FRONTEND_HANDOFF.md`.

The `20261213080421_OfferOutOfStockSince` migration records when each Company offer runs out of stock. A product
whose offers are all at zero stays on the storefront as unavailable (`isAvailable: false`) for
`Storefront:OutOfStockVisibleDays` (default 7; `0` hides it at once), then is hidden. Offers already at zero when the
migration runs start their period at that moment.

The `ListIndexes` migration (2026-12-13) adds list indexes for Orders, order parts, notifications and the Admin
product list. The storefront list and the search index are kept in memory and rebuilt in the background at most once a
minute, so catalog changes reach list membership and order within about a minute. See BUSINESS_REVIEW.md for the
measurements.

The `UnifiedSearch` migration (2026-12-13) applies one search rule to every list (Arabic letter variants, diacritics,
Arabic digits, case; words in any order), adds a normalized search column for users, and limits user full names to 150
characters (longer existing names are trimmed).

Product images are uploaded as files (`POST /api/products/{id}/images`, multipart field
`file`, JPEG/PNG/WebP up to 5 MB). `LocalFileStorage` saves them under a random name in
`Storage:UploadsPath` (default: an `uploads` folder in the API's content root) and the API
serves that folder read-only at `/uploads`; the database stores the address, such as
`/uploads/products/5/<name>.jpg`. On a hosted server set `Storage:UploadsPath` to a folder
outside the deploy folder (so a redeploy keeps the images), give the app pool write access,
and include it in backups. `Storage:PublicBaseUrl` (optional) makes new addresses full URLs,
for example when the files are later served from a CDN.

## Stack

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core 10
- SQL Server
- ASP.NET Core Identity database schema
- Built-in OpenAPI

## Solution structure

The enforced layer rules and the workflow for future changes are in
[ARCHITECTURE.md](ARCHITECTURE.md). Catalog, account, and role behavior is
orchestrated by Application use cases; Infrastructure implements persistence and
Identity ports; API controllers map use-case results to HTTP.

```text
Ecommerce.MVP.sln
src/
  Ecommerce.API
  Ecommerce.Application
  Ecommerce.Domain
  Ecommerce.Infrastructure
```

### References

```text
Ecommerce.API
  -> Ecommerce.Application
  -> Ecommerce.Infrastructure

Ecommerce.Application
  -> Ecommerce.Domain

Ecommerce.Infrastructure
  -> Ecommerce.Application
  -> Ecommerce.Domain
```

## Current MVP model

### Catalog

```text
Company 1 ---- N Brand
Brand   1 ---- N Product
Category 1 --- N Product
Category 1 --- N Category (Parent / Children)
Product 1 ---- N ProductVariant
Product 1 ---- N ProductImage
ProductVariant 0..1 ---- N ProductImage

AttributeDefinition 1 ---- N AttributeValue
ProductVariant N ---- N AttributeValue
                  via VariantAttributeValue
```

`ProductVariant` does NOT contain Color, Size, Storage, RAM columns.

Dynamic properties are stored using:

- AttributeDefinition
- AttributeValue
- VariantAttributeValue

A product that has no selectable options should still have one ProductVariant,
because SKU, Price and Stock are stored on ProductVariant.

### Customer / Commerce

```text
ApplicationUser 1 ---- N Address
ApplicationUser 1 ---- 0..1 Cart
Cart 1 ---- N CartItem
CartItem N ---- 1 ProductVariant

ApplicationUser 1 ---- N Order
Order 1 ---- 1 OrderAddress
Order 1 ---- N OrderItem
OrderItem N ---- 1 ProductVariant
Order 1 ---- 0..1 Payment
```

`OrderAddress` is a snapshot table. It is intentionally separate from the user's
saved `Address`, so editing/deleting a saved address never changes an old order.

`OrderItem` also stores snapshot fields:

- ProductName
- VariantDescription
- Sku
- UnitPrice
- Quantity
- Total

## Important database constraints

- Company Name unique.
- Brand Name unique inside Company.
- Category Slug unique.
- Product Slug unique.
- ProductVariant Sku unique.
- Barcode unique when not null.
- One active Cart row per User.
- The same ProductVariant cannot appear twice in one Cart.
- One OrderAddress per Order.
- One Payment per Order.
- Price and Stock cannot be negative.
- CartItem / OrderItem quantity must be greater than zero.
- VariantAttributeValue uses a composite primary key.

## Before running

Install .NET 10 SDK and SQL Server.

Update this connection string in:

`src/Ecommerce.API/appsettings.json`

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=EcommerceMvpDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

## Restore

```bash
dotnet restore Ecommerce.MVP.sln
```

## EF Core CLI

Install once:

```bash
dotnet tool install --global dotnet-ef --version 10.0.11
```

Or update it:

```bash
dotnet tool update --global dotnet-ef --version 10.0.11
```

## Create the first migration

Run from the solution directory:

```bash
dotnet ef migrations add InitialCreate \
  --project src/Ecommerce.Infrastructure \
  --startup-project src/Ecommerce.API \
  --output-dir Persistence/Migrations
```

Windows Package Manager Console alternative:

```powershell
Add-Migration InitialCreate -Project Ecommerce.Infrastructure -StartupProject Ecommerce.API -OutputDir Persistence/Migrations
```

## Create/update database

```bash
dotnet ef database update \
  --project src/Ecommerce.Infrastructure \
  --startup-project src/Ecommerce.API
```

## Run

```bash
dotnet run --project src/Ecommerce.API
```

Open the OpenAPI JSON endpoint shown in the console, normally:

```text
/openapi/v1.json
```

Also test:

```text
GET /api/system/ping
GET /api/system/database
```

## Original starter implementation order (historical)

1. Initial migration + inspect SQL tables.
2. Admin authentication / authorization.
3. Company CRUD.
4. Brand CRUD.
5. Category CRUD.
6. AttributeDefinition / AttributeValue CRUD.
7. Product + ProductVariant + ProductImage.
8. Public product listing.
9. Product details + variant selection.
10. Cart.
11. Checkout / Address selection.
12. Order + OrderAddress snapshot + OrderItem snapshots.
13. Cash on Delivery payment record.
14. Online payment gateway later.

## Note

This package is a clean starter project for the agreed database/model phase.
No generated EF migration is included because migrations should be produced by
the installed .NET SDK against your local project and connection environment.

## Visual Studio Package Manager Console

Set:

- Startup Project: `Ecommerce.API`
- Default project in Package Manager Console: `Ecommerce.Infrastructure`

Then run:

```powershell
Add-Migration InitialCreate -Project Ecommerce.Infrastructure -StartupProject Ecommerce.API -OutputDir Persistence/Migrations
Update-Database -Project Ecommerce.Infrastructure -StartupProject Ecommerce.API
```

If Visual Studio only prints `Build failed`, use `Build > Rebuild Solution`
and inspect `View > Error List` or the Build output for the actual compiler error.
