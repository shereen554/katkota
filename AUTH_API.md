# Authentication API

This project serves a .NET API only; it has no frontend or Razor pages.
Send JSON with `Content-Type: application/json`. Use `Accept-Language: ar`
(default) or `Accept-Language: en` for authentication validation messages.

## Register

`POST /api/auth/register`

```json
{
  "fullName": "Example Customer",
  "email": "customer@example.com",
  "password": "ExamplePass123",
  "confirmPassword": "ExamplePass123"
}
```

Returns `201` with `id`, `fullName`, `email`, and `roles: ["Customer"]`.
The role is assigned on the server, inside the same transaction as user creation.
Public registration cannot choose a role. Registration does not sign in.

## Login

`POST /api/auth/login`

```json
{ "email": "customer@example.com", "password": "ExamplePass123" }
```

Returns `tokenType`, `accessToken`, `expiresIn` (900 seconds), and `refreshToken`.
The access token is a signed JWT. The refresh token is opaque, single-use, and
valid for seven days. A new login replaces the previous refresh token.
Invalid credentials return `401`; invalid input returns `400` validation JSON.
Inactive accounts cannot sign in. Failed passwords count toward Identity lockout.

## Current user

`GET /api/auth/me`

Send `Authorization: Bearer <accessToken>`. Returns the user's id, name, email,
roles and `companies` (the Companies the user belongs to: `id`, `name`, `isActive`; empty for Customers);
missing or invalid credentials return `401`, without HTML redirects.

A Company user may belong to several Companies. Use a `companies[].id` as the `companyId` in
`/api/companies/{companyId}/...` routes (show a Company picker when there is more than one). Inactive Companies are
listed but cannot be managed. Admins can open any Company from `GET /api/companies`.

```json
{ "id": "…", "fullName": "Demo North Company", "email": "demo-north@example.com", "roles": ["Company"],
  "companies": [{ "id": 9, "name": "Demo North Company", "isActive": true }] }
```

## Refresh

`POST /api/auth/refresh`

```json
{ "refreshToken": "<refreshToken>" }
```

Returns a new token response and invalidates the submitted refresh token.
Invalid, expired, or already used tokens and inactive or locked accounts return
`401`. Identity security stamps are checked on refresh. The client signs out
by discarding its tokens; access tokens expire naturally. Configure the same
strong `Jwt:SigningKey` on every API instance and use HTTPS in deployment.

## Request limits (Admin settings)

`GET/PUT /api/admin/security/rate-limits` (Admin). Defaults and meaning:

| Field | Default | Meaning |
| --- | --- | --- |
| `loginMaxFailures` / `loginWindowMinutes` / `loginBlockMinutes` | 5 / 15 / 15 | Login throttling: 5 wrong passwords for the same email from the same device (IP) within 15 minutes block that pair for 15 minutes. |
| `registerPerHour` | 5 | New accounts per device per hour. |
| `chatMessagesPerMinute` | 20 | Chat messages per user per minute. |
| `refreshPerMinute` | 30 | Token refreshes per device per minute. |

Over a limit: `429` with a `Retry-After` header and `{ code: "too_many_attempts" | "too_many_requests", message,
retryAfterSeconds }`. Changes apply immediately. Counters are in memory, so they reset when the API restarts.
Identity account lockout stays as a safety net against guessing from many devices: 20 failures lock the account
for 15 minutes. Behind a reverse proxy, configure forwarded headers so the real client IP is used.
