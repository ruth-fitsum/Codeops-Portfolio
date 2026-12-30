# Day 24 Exercises — Hardening, Toggleable Infrastructure, Logging, Swagger & Postman

## 1–2. Ninety-Minute Hard-Thing Drill & Disabling the Guard
- **Hard thing:** Enforcing atomic slot acquisition and legal state transitions without double-booking under concurrent requests.
- **Disabling `IConcurrencyGuard` (`IsEnabled = false`):** `POST /api/v1/appointments` loses atomic slot-locking protection and allows a second booking on an already-booked slot instead of returning `409 Conflict`, while read/not-found routes remain unchanged.

## 3. Three Known Limitations (Mechanism, Boundary & Real Solution)
1. **In-Memory Store & Per-Process Lock (`ClinicHardeningStore`):** Bounded to a single process and volatile across restarts or multiple API instances; in production, use a relational database with unique constraints, transactions, and optimistic row-version concurrency (`xmin` / `RowVersion`).
2. **In-Memory Audit Bag (`FakeAuditLogger`):** Bounded to process memory with no durable sink or query retention; in production, write structured audit events to a durable database table or append-only log/event pipeline.
3. **Environment/Config Toggle State (`AuditLog:Enabled`):** Managed per process instance without dynamic distributed config push; in production, pair feature flags/config with centralized configuration and observable audit/health telemetry.

## 4–5. Toggleable Infrastructure & Clean Logging Check
- `FakeAuditLogger` implements `IAuditLogger` by default and can be switched off via `AuditLog:Enabled = false`.
- Structured logs record only action, actor ID, and target ID—never bearer tokens, passwords, user emails, or clinical note text.

## 6–8. Swagger Authorize, Exported OpenAPI, 12-Scenario Postman Suite & Clean Clone
- Swagger UI configures the `Bearer` security scheme so clicking **Authorize** attaches the `Authorization: Bearer <token>` header to requests, and `docs/openapi.json` is exported last.
- `postman/day24-12-scenarios.postman_collection.json` defines all twelve scenarios to run twice untouched, paired with clean-clone instructions from a fresh folder.
