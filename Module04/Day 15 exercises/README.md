# Day 15 — Notifications, Templates, Retries & Domain Events

## Notification Matrix
| Event Raised | Channel | Recipient | Trigger Condition | Template / Payload | Cache / Delivery Guarantee |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `OrderPlaced` | Email (`.eml` outbox) | Customer | Order persisted and `OrderPlaced` domain event handled outside `OrderService` | `order-confirmed` (HTML + Plain Text, HTML-encoded fields, `ETB` 2 decimals, `Africa/Addis_Ababa` local time) | Retry with exponential backoff + idempotency key (`1` message produced) |
| `OrderPlaced` | SMS | Customer | Order persisted and `OrderPlaced` domain event handled outside `OrderService` | Order confirmation SMS summary | At-least-once retry guarded by idempotency key |
| `MenuPhotoUpdated` | None (In-app/API) | Public / Owner | `PUT /api/menus/{menuItemId}/photo` succeeds | Metadata response only (`displayName`, `contentType`, `sizeBytes`) | No email/SMS sent; `GET` uses `Cache-Control: public, max-age=86400` |
| `DeliveryConfirmationUploaded` | None (In-app/API) | Customer / Courier | `PUT /api/deliveries/{deliveryId}/confirmation` succeeds | Metadata response only (`displayName`, `contentType`, `sizeBytes`) | No email/SMS sent; `GET` uses `Cache-Control: private, no-store` |

## SMS Character Count & Amharic Note
- **English SMS (`100` chars):** `Order #ORD-1042 confirmed! Total: 1450.50 ETB. Placed: 2026-12-14 21:49 EAT. Thank you!`
- **Amharic SMS (`104` chars):** `ትዕዛዝ #ORD-1042 ተረጋግጧል! ድምር: 1450.50 ብር። ሰዓት: 2026-12-14 21:49 EAT። እናመሰግናለን!`
- **One-line Amharic impact:** Amharic Ethiopic syllables and punctuation shift the raw character count slightly (`100` to `104` characters here) and force UCS-2/UTF-16 SMS encoding (70 characters per single SMS segment instead of 160 GSM-7 characters).
