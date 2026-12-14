# Category management API

All endpoints require an active Admin's `Authorization: Bearer <accessToken>`.
These are management endpoints; listing includes both active and inactive categories.
Deleted categories are excluded. Apply the catalog integer-ID migration before running this API.

| Method | Endpoint | Result |
| --- | --- | --- |
| GET | `/api/categories` | 200: category array |
| GET | `/api/categories/{categoryId}` | 200: category |
| POST | `/api/categories` | 201: created category and Location header |
| PUT | `/api/categories/{categoryId}` | 200: updated category |
| DELETE | `/api/categories/{categoryId}` | 204: soft deleted |

POST and PUT accept the same JSON. PUT replaces all editable fields; send all
fields whose values should be retained.

```json
{
  "name": "إلكترونيات",
  "slug": "electronics",
  "description": "أجهزة وإكسسوارات",
  "imageUrl": "https://example.com/images/electronics.jpg",
  "parentCategoryId": null,
  "isActive": true
}
```

`name` and `slug` are required (200 and 220 characters maximum). Slugs accept
Arabic/English letters and numbers separated by hyphens, and are stored in
lowercase. An existing non-deleted category cannot have the same slug.
`imageUrl` is optional, must be a valid URL, and has a 1000-character maximum.
Set `parentCategoryId` to an existing category integer ID for a subcategory, or null
for a root. Self-parenting and indirect cycles are rejected. `isActive` defaults
to true; inactive categories remain visible in these admin endpoints.

Responses contain `id`, the editable fields, `createdAt`, and `updatedAt`.
Errors: 400 for invalid input/parent/cycle; 401 without authentication; 403 for
non-admins; 404 for missing/deleted categories; 409 for duplicate slugs or deletion
of a category still referenced by non-deleted products or subcategories.
Move or delete those records before deleting the parent category.

Errors and validation support `Accept-Language: ar` (default) or `en`.
Category content is returned as stored: the existing model has one name and
description, not separate translated fields.

Run `./tests/categories-smoke.ps1` against the local API/database for integration
checks. It creates temporary accounts/categories and removes them in finally.
