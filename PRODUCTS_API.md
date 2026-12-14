# Product management API

API only. All routes require `Authorization: Bearer <accessToken>` from a current
Admin. Errors support `Accept-Language: ar` (default) or `en`.

| Method | Route | Result |
| --- | --- | --- |
| GET | `/api/products` | 200: all non-deleted products, including inactive ones |
| GET | `/api/products?categoryId={categoryId}` | 200: products assigned directly to this category |
| GET | `/api/products/{id}` | 200: product details |
| POST | `/api/products` | 201: product and Location header |
| PUT | `/api/products/{id}` | 200: updated product |
| DELETE | `/api/products/{id}` | 204: soft deletion |

POST/PUT body (replace both example IDs with existing record IDs):

```json
{
  "name": "هاتف جديد",
  "slug": "new-phone",
  "shortDescription": "هاتف ذكي",
  "description": "تفاصيل المنتج",
  "categoryId": 1,
  "brandId": 2,
  "isActive": true,
  "isFeatured": false
}
```

`CategoryId` assigns the product to a category. Change it in PUT to move the product
to another category. PUT replaces all editable fields; send the complete body.
`BrandId` is optional; send null or omit it for a product without a Brand. A
provided Brand ID and the Category ID must reference existing, non-deleted
records. Inactive records remain valid for admin catalog preparation. No category
or brand is created implicitly. An existing product with Company offers cannot
move to another Brand; it can become unbranded.

Name is required (250 characters maximum), slug is required (280 maximum) and
unique among non-deleted products. Slugs use letters/numbers separated by hyphens
and are stored lowercase. Short description is optional (1000 maximum).
Responses include the editable fields, `id`, `createdAt`, and `updatedAt`.

Missing or deleted products return 404. Invalid input/category/brand returns 400.
Duplicate slugs return 409. Deleting a product with non-deleted variants or images
returns 409: remove those dependencies first or set `isActive` to false.
Soft-deleted products are hidden from GET and cannot be updated. Their slug can
be reused. A category with a non-deleted product cannot be deleted.

This CRUD manages the Product entity's metadata. SKU and options belong to
ProductVariant. Customer sale prices and stock belong to CompanyVariantOffers;
the old Variant price/stock fields remain for Admin API compatibility.
A product still needs a variant before it can be offered for purchase. Product
names/descriptions are stored as supplied, not automatically translated.

Migration `20261116110000_OptionalProductBrand` makes BrandId nullable. With the local API running, `./tests/products-smoke.ps1`
checks authorization, CRUD, category reassignment/filtering, relationship validation,
duplicate slugs, dependency protection and soft deletion. It uses the database in
appsettings.json, creates disposable users/catalog fixtures, and cleans them up.
