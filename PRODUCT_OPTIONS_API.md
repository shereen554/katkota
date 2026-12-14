# Product options and variants API

A Variant has no price or stock of its own. Each Company sets its price, stock and
discount through `CompanyVariantOffers` (see COMPANY_FOUNDATION.md). The legacy
`price`, `stockQuantity` and `oldPrice` Variant fields were removed on 2026-11-23
(migration `SchemaCleanupShipmentsHistory`); extra fields sent by old clients are ignored.

These endpoints require a current Admin account. IDs for attributes, values, and
variants are GUIDs; the Product ID is an integer. Send JSON and use
`Accept-Language: ar` or `en` for validation and business messages.

## Dynamic attributes

`GET /api/attributes` lists attributes. `POST /api/attributes` creates one:

```json
{ "name": "Color", "displayName": "Color", "isActive": true }
```

Use `GET`, `PUT`, and `DELETE /api/attributes/{attributeId}` for one attribute.
Names are unique. Deletion is soft and is rejected while values remain.

Use `GET` and `POST /api/attributes/{attributeId}/values` to list or create
values. `GET`, `PUT`, and `DELETE /api/attributes/{attributeId}/values/{valueId}`
operate on one value:

```json
{ "value": "Black", "sortOrder": 0 }
```

Values must be unique within their attribute. A value used by a variant cannot
be deleted. `PUT` replaces the editable fields.

## Product variants

Use `GET` and `POST /api/products/{productId}/variants` to list or create
variants. `GET`, `PUT`, and `DELETE /api/products/{productId}/variants/{variantId}`
operate on one variant:

```json
{
  "sku": "PHONE-BLACK-128",
  "barcode": null,
  "isActive": true,
  "attributeValueIds": ["00000000-0000-0000-0000-000000000001"]
}
```

The attribute value IDs must exist, belong to different active attributes,
and be unique within the array. An empty array is valid for a product with no
selectable options; only one such variant is allowed per product. SKU is unique
globally, and barcode is unique when supplied. The same combination of option
values cannot occur twice for one product.
The response includes each selected option's attribute name and value.

Deletion is soft. A variant referenced by a cart item, order item, or image
cannot be deleted. Image management remains separate work.
