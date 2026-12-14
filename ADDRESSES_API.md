# Customer Addresses API

Saved Customer addresses from Notion section 8.

## Access

`CurrentCustomer` policy, same as the Cart: active, unlocked `Customer` account, checked against the database
on every request. Admin/Company accounts get 403, anonymous requests 401. A Customer only sees and changes
their own addresses; another Customer's address id returns 404.

## Endpoints

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/addresses` | 200 list, default first then newest |
| GET | `/api/addresses/{addressId}` | 200 address |
| POST | `/api/addresses` | 201 address |
| PUT | `/api/addresses/{addressId}` | 200 address |
| DELETE | `/api/addresses/{addressId}` | 204 (soft delete) |

## Request body

```json
{
  "title": "Home",          // optional, max 100
  "fullName": "Name",       // required, max 200
  "phone": "+20 100 000 0000", // required, 7-30 chars, digits/spaces/dashes, optional leading +
  "country": "Egypt",       // required, max 100
  "city": "Cairo",          // required, max 100
  "area": null,             // optional, max 100
  "street": "1 Test St",    // required, max 250
  "building": null, "floor": null, "apartment": null, // optional
  "isDefault": false,
  "deliveryZoneId": 1
}
```

Text is trimmed; empty optional fields are stored as null.

## Default address rules

- A Customer can have several addresses and at most one default (enforced by a unique database index).
- The first address is always the default.
- Setting `isDefault: true` on create/update moves the default to that address.
- Sending `isDefault: false` for the current default does not remove it; move it by making another address default.
- Deleting the default promotes the most recently created remaining address.

These default rules are implementation choices; Notion only requires several saved addresses.

## Orders

Checkout must verify the chosen address belongs to the current Customer and copy it into `OrderAddress`.
Editing or deleting a saved address does not change existing orders (Notion section 8).

## Open question

Notion section 14 asks whether Governorate/City should be structured data. Since 2026-11-23 the governorate is
structured: `deliveryZoneId` (required, an active governorate from `GET /api/delivery`) decides the delivery fee,
and responses include `deliveryZoneId` and `governorate`. City, Area and Country stay free text. Addresses saved
before this change have `deliveryZoneId: null` and must be edited before checkout (400 `address_zone_required`).
Errors: 400 `invalid_delivery_zone` when the governorate is missing, unknown or inactive.
