# Order chat

Business rules: Notion section 9 (a Customer–Admin conversation for every regular Order) and 15.5 (SHEIN requests),
plus the user's 2026-11-24 decisions: images are https links only (no upload), conversations stay open but the Admin
can close and reopen them, and Admin replies send no WhatsApp message (decided 2026-11-24; the setting stays off).
Migration: `OrderChat`.

## Rules

- One conversation per Order and one per SHEIN request, created with the first message (Customer or Admin).
- A message has `text` (up to 2000 characters) and/or `imageUrl` (https link). `sender`: `Customer`, `Admin` or
  `System`. Companies are not part of the chat.
- SHEIN: sending a quote (`PUT /api/admin/shein/requests/{id}/quote`) adds a `System` message of kind `SheinQuote`
  with `quoteUnitPrice`, `quoteTotal`, `quoteDeposit`, `quoteExpiresAt`. The Customer answers with the existing
  `POST /api/shein/requests/{id}/accept` or `/reject`.
- No real-time push. Poll a thread with `after` = the newest `createdAt` you have; load older messages with `before`.
  Without either, the newest `take` messages (default 50, max 100) come back oldest first.
- Opening a thread marks it read for the reader. Admin read state is shared: any Admin reading it marks it read.
- Notifications (in-app, type `NewMessage`): one per turn, not per message. When the Customer starts writing,
  every Admin is notified; when an Admin replies, the Customer is notified.
- Closed conversations are read-only for both sides (409 `conversation_closed`) until reopened.
- WhatsApp on Admin reply: `Chat:WhatsAppOnAdminReply` in appsettings, `false` by default (template
  `chat_admin_reply`). WhatsApp messages are still only logged until a provider exists.

## Endpoints

| Who | Endpoint | Purpose |
| --- | --- | --- |
| Customer | `GET/POST /api/orders/{orderId}/messages` | Thread of my Order / send `{ text, imageUrl }`. |
| Customer | `GET/POST /api/shein/requests/{requestId}/messages` | Same for my SHEIN request. |
| Customer | `GET /api/conversations`, `GET /api/conversations/unread-count` | My conversations with `unreadCount`. |
| Admin | `GET /api/admin/conversations` | Inbox: `needsReply=true` (last message from the Customer), `closed`, `search` (order number or `SHEIN-<id>`). |
| Admin | `GET /api/admin/conversations/unread-count` | Customer messages no Admin has read. |
| Admin | `GET/POST /api/admin/orders/{orderId}/messages`, `GET/POST /api/admin/shein/requests/{requestId}/messages` | Read and reply (can start a conversation). |
| Admin | `POST /api/admin/conversations/{id}/close`, `.../reopen` | Close (read-only) or reopen. |

Errors: 400 `invalid_message`, 400 `invalid_image_url`, 404 `order_not_found` / `shein_request_not_found`
(also for another Customer's Order), 409 `conversation_closed`.

## Storage

Text messages take about 1 KB each. Images are links, so nothing is stored on the server for them.

## Unread counters

Each conversation keeps `AdminUnreadCount` and `CustomerUnreadCount` (a counter cache). A new message adds 1 to the
other side's counter with an atomic SQL increment; opening the thread sets the reader's counter to 0 (and writes
nothing when it is already 0). Unread badges sum these counters only, never the messages.
