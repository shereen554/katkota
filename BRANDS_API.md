# Shared brands API

Brand names are unique across the catalog. A Brand has one canonical row; CompanyBrands links it to any number of companies. The database enforces uniqueness on trimmed, uppercased active Brand names and on each (CompanyId, BrandId) pair. Soft-deleted Brand names may be reused.

The global `/api/brands` endpoints require a current Admin account. An Admin creates a Company and its account; a Company account manages its own Brand links through `/api/companies/{companyId}/brands`. See `COMPANY_FOUNDATION.md`.

| Method | Endpoint | Meaning |
| --- | --- | --- |
| GET | /api/brands?companyId={id} | List shared Brands linked to a Company |
| POST | /api/brands | Create one Brand and its first Company link |
| PUT | /api/brands/{id} | Update metadata and ensure companyId is linked |
| PUT | /api/brands/{id}/companies/{companyId} | Link an existing Brand; repeated requests succeed without a duplicate |
| DELETE | /api/brands/{id}/companies/{companyId} | Remove one Company link |
| DELETE | /api/brands/{id} | Soft-delete only after all Company links and Products are removed |

POST/PUT bodies retain name, companyId, logoUrl, description, and isActive. Responses return companyIds instead of one companyId. If a Brand name already exists globally, POST returns 409; find the existing Brand and use the link endpoint. Name comparison trims outer spaces and ignores case according to SQL Server collation.

Migration 20261116090000_SharedBrands moves old Company links to the join table, selects the lowest ID for duplicate active Brand names, redirects all Products to that ID, and removes duplicate Brand rows. Metadata on the lowest ID is retained. Take a backup before applying this irreversible merge.

Company-specific prices and stock are now represented by `CompanyVariantOffers`, added by the following migration. Legacy Variant prices remain unchanged for API compatibility.
