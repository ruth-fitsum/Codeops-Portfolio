# Day 15 Mini Project — Event-Driven Notification System

## Notification Matrix
| Event | Channel(s) | Transactional? | Preferences Checked? | Subject Line Policy | Retry / Delivery Guarantee |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `OrderPlaced` | `Email`, `Sms` | Yes | No (exempt) | Generic order confirmation only; no customer name, amount, or delivery area | Queued for background dispatch; exponential backoff up to 5 attempts; idempotency key; dead-letter table on exhaustion |
| `DeliveryConfirmationUploaded` | `Email`, `Sms` | Yes | No (exempt) | Generic delivery confirmation notice only; no name, amount, or area | Queued for background dispatch; exponential backoff up to 5 attempts; idempotency key; dead-letter table on exhaustion |
| `MenuPhotoUpdated` | `Email`, `Sms` | No (non-transactional) | Yes (user channel preferences checked) | Generic catalog update notice only; no name, amount, or area | Queued for background dispatch; exponential backoff up to 5 attempts; idempotency key; dead-letter table on exhaustion |

## Key Safety & Architecture Rules
- **Non-blocking requests:** Raising/queuing notifications enqueues work to a background worker (`Channel.Writer`) without waiting on SMTP or file I/O.
- **No real email addresses in seed data:** All seeded recipients use synthetic `.example` / `.invalid` addresses.
- **Subject lines:** Never contain customer names, monetary amounts, or delivery areas.
- **HTML & Plain Text parity + HTML encoding:** Every value interpolated into HTML is passed through `WebUtility.HtmlEncode`, and HTML and plain text bodies convey the exact same information.
- **Secrets & Outbox:** Outbox files (`outbox/`, `*.eml`) are gitignored, and provider credentials belong in .NET User Secrets (`dotnet user-secrets`), never `appsettings.json`.
