# Company management API

Matches the [business requirements](https://app.notion.com/p/Ecommerce-Business-Product-Requirements-3dffabe142b081778460eb1506e87f13): an Admin creates Companies before creating Brands. All endpoints require `Authorization: Bearer <accessToken>` for a current Admin. The same descriptions, request examples, and responses appear in Development Swagger at `/swagger`.

| Method | Endpoint | Purpose | Success |
| --- | --- | --- | --- |
| GET | `/api/companies` | List non-deleted companies, including inactive ones | 200 array |
| GET | `/api/companies/{companyId}` | Company details | 200 object |
| POST | `/api/companies` | Create a company | 201 object + Location |
| PUT | `/api/companies/{companyId}` | Replace editable company fields | 200 object |
| DELETE | `/api/companies/{companyId}` | Soft-delete a company | 204, no body |

POST and PUT body:

```json
{
  "name": "Example Company",
  "logoUrl": "https://example.com/company.png",
  "description": "Company description",
  "website": "https://example.com",
  "isActive": true
}
```

`name` is required, trimmed and unique among non-deleted companies (maximum 200 characters). `logoUrl` is an optional valid URL (maximum 1000 characters); `website` is an optional valid URL (maximum 500 characters). Both URLs are strings, not uploaded files. `description` is optional, `isActive` defaults to true. PUT requires the complete desired body; omitting optional fields resets them. The response additionally contains `id`, `createdAt`, and `updatedAt` (null before an update).

Missing/deleted companies return 404; malformed input returns 400; duplicate names and attempts to delete a company still referenced by non-deleted Brands return 409. Move or delete Brands first, or deactivate the Company. Soft-deleted companies cannot be updated and their name can be reused. Error messages support `Accept-Language: ar` or `en`.

Use `GET /api/companies` to populate Company choices for Brand forms; use the selected integer `id` as `companyId` in Brand POST/PUT.
