# Roles API (.NET API only)

All endpoints require `Authorization: Bearer <accessToken>` for an active,
unlocked user currently assigned `Admin`. Membership is checked in the database
on each request, so a removed administrator cannot use an old token to manage roles.
Use `Accept-Language: ar` or `en` for validation/error messages.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/roles` | List roles (`id`, `name`) |
| GET | `/api/roles/{roleId}` | Read a role |
| POST | `/api/roles` | Create a role |
| PUT | `/api/roles/{roleId}` | Rename a custom role |
| DELETE | `/api/roles/{roleId}` | Delete an unassigned custom role |
| GET | `/api/users/{userId}/roles` | List a user's roles (`id`, `name`) |
| PUT | `/api/users/{userId}/roles/{roleId}` | Assign a role, preserving other roles |
| DELETE | `/api/users/{userId}/roles/{roleId}` | Remove a role assignment |

Create/update JSON:

```json
{ "name": "Support" }
```

User and role IDs are GUIDs. Assignment/removal require no body, return `204`,
and are idempotent. Creation returns `201` with the new role and a Location header.
Update returns `200`, and deletion returns `204`.

Errors: `400` invalid input, `401` missing/invalid token, `403` not a current admin,
`404` missing user/role, `409` duplicate name or protected/in-use role.
`Admin` and `Customer` are system roles and cannot be renamed or deleted.
Remove all user assignments before deleting a custom role. The last active admin's
Admin assignment cannot be removed. Public registration still assigns only Customer.

After changing roles, refresh or sign in again to obtain updated role claims for
other APIs using token-based role checks. These management APIs check live membership.

## First administrator

An existing Admin can assign Admin to another user through this API. If no Admin
user exists yet, a trusted database operator must provision the first administrator
for an explicitly chosen existing user. There is intentionally no public API to
promote yourself, and no default administrator password. No existing user is
automatically promoted by this feature.

## Integration smoke test

With the API running on localhost:5188, execute `./tests/roles-smoke.ps1` from
PowerShell using a Windows identity with access to the configured SQL database.
It creates disposable users and roles, bootstraps its own test Admin, verifies
CRUD/authorization/assignment behavior, and removes only those test records in
`finally`. It reads the connection string from `appsettings.json`; run against
the matching local development API/database.
