# Cart API

Customer cart from Notion section 7, extended with Company offers (see COMPANY_FOUNDATION.md).
A cart line is **one Product Variant from one Company offer**.

## Access

All endpoints use the `CurrentCustomer` policy: an authenticated, active, unlocked account in the
`Customer` role, checked against the database on every request. Admin and Company accounts get 403;
anonymous requests get 401. Each Customer can only see and change their own cart.

## Endpoints

| Method | Route | Body | Success |
| --- | --- | --- | --- |
| GET | `/api/cart` | - | 200 `CartView` (empty cart when none exists) |
| POST | `/api/cart/items` | `{ productVariantId, companyId, quantity }` (quantity defaults to 1) | 200 `CartView` |
| PUT | `/api/cart/items/{itemId}` | `{ quantity }` | 200 `CartView` |
| DELETE | `/api/cart/items/{itemId}` | - | 204 |
| DELETE | `/api/cart` | - | 204 (removes all lines) |

Take `productVariantId` and `companyId` from `GET /api/storefront/products/{id}` → `variants[].offers[]`.

## Rules

- One active cart per Customer. It is created on the first add.
- Adding the same Variant from the same Company again adds to the existing quantity.
  The same Variant from another Company is a separate line with its own price.
- Quantity must be greater than zero. Add/update rejects a total quantity above the offer's current stock.
- The offer must be purchasable: offer, Company, Variant, Product and Category active, and Brand active when present
  (same rules as the storefront).
- No price is stored on the cart. `unitPrice` and `lineTotal` come from the live offer every time, including an active Company discount. During a discount, `originalUnitPrice` and `discountPercent` are also returned (otherwise null).
- Lines that later become unavailable stay in the cart with `isAvailable: false` and are excluded from `subtotal`.
  `hasEnoughStock` is false when stock dropped below the line quantity. `canCheckout` is true only when the cart
  has lines and all are available with enough stock. Final stock is still checked again at checkout (Notion section 7).
- Removing a Company offer removes its lines from all carts.

## Response

```json
{
  "id": "guid | null",
  "items": [{
    "id": "guid", "productId": 1, "productName": "Demo Phone", "productSlug": "demo-phone",
    "productVariantId": "guid", "sku": "DEMO-PHONE-128", "options": [],
    "companyId": 1, "companyName": "Demo North Company",
    "unitPrice": 100, "quantity": 2, "lineTotal": 200,
    "availableStock": 10, "isAvailable": true, "hasEnoughStock": true
  }],
  "totalQuantity": 2,
  "subtotal": 200,
  "canCheckout": true
}
```

## Errors

| Status | code | When |
| --- | --- | --- |
| 400 | validation | missing variant/company or quantity < 1 |
| 400 | `invalid_quantity` | quantity < 1 |
| 400 | `offer_unavailable` | offer does not exist or is not purchasable |
| 404 | `cart_item_not_found` | item is not in the current Customer's cart |
| 409 | `insufficient_stock` | requested total quantity exceeds offer stock |
| 409 | `cart_conflict` | concurrent change; retry |

Messages are localized (Arabic/English) from `Accept-Language`.

## Not decided yet (Notion section 14)

Cart expiration, stock reservation, and guest checkout are open business questions and are not implemented.
