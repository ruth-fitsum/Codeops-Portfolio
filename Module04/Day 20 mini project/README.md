# Day 20 Mini Project — Hardened API & Platform Summary

## 1. Overview
A hardened .NET Web API and background worker system combining authenticated order management, resource-authorized real-time updates (`/hubs/orders`), resilient AI complaint classification, bounded background queues, scheduled jobs (`Africa/Addis_Ababa` / `EAT`), and automated Newman regression testing.

## 2. Architecture & Request Pipeline
Middleware runs in explicit order: `UseCors()` -> `UseAuthentication()` -> `UseAuthorization()`, followed by explicit `.RequireAuthorization()` or `.AllowAnonymous()` policies on every endpoint and hub.

## 3. Domain & Event Flow
Placing an order executes all five downstream effects while remaining resilient when optional/external dependencies fail:
1. Order persisted in store
2. `OrderPlaced` domain event raised
3. Email notification job enqueued off-request
4. SMS notification job enqueued off-request
5. Live hub status update (`OrderHub`) / workflow audit recorded

## 4. Authorization & Security
Every HTTP endpoint and SignalR hub is explicitly marked authorized or anonymous; resource checks enforce ownership/roles (`403` on HTTP, `HubException` on hub group join), and secrets live in environment/user secrets rather than source control.

## 5. Notifications & Localization
Transactional notifications bypass channel opt-outs, templates escape HTML and keep HTML/plain-text aligned, subject lines omit names/amounts/areas, totals format to two decimals in `ETB`, and timestamps convert from UTC to Addis Ababa local time (`EAT`, `UTC+3`).

## 6. Real-Time Hub (`/hubs/orders`)
`OrderHub` requires authentication, checks order access before joining `orders:{orderId}`, pushes minimal `OrderStatusChangeDto` change payloads, and supports client auto-reconnect with group re-join and HTTP state refetch.

## 7. AI Complaint Classification
`POST /api/v1/orders/{id}/complaints` stores the complaint and returns `201 Created` immediately before background classification; `IAiClient` uses a typed `HttpClient` with explicit timeout, `temperature = 0`, token-budget options, PII redaction, token-count-only logging, four-step coercion to `Other`, and content-hash caching that never caches failures.

## 8. Background Workers & Schedules
Bounded `Channel<T>` queues use `IServiceScopeFactory` (one scope per job), pass `stoppingToken` to delays and calls, avoid `.Result`/`.Wait()`, synchronize singleton state, run hourly orphan cleanup, and run the daily digest at `21:00` Addis local time.

## 9. Degradation Matrix
| Subsystem | Failure Mode | Customer Impact | System Behavior |
| :--- | :--- | :--- | :--- |
| Mail server / outbox | Timeout / unavailable | Order still accepted; no request waits | Retries with backoff + idempotency; dead-letters on exhaustion |
| AI provider | Timeout / `5xx` / invalid JSON / disabled | Complaint still saved (`201 Created`) | Coerces to `Other`; never caches failures; logs token counts only |
| File storage | Disk error / missing file | Clean error or cache header response | Orphan sweeper continues safely with `stoppingToken` |

## 10. Liveness, Readiness & Startup Validation
`GET /health/live` verifies process liveness; `GET /health/ready` checks only hard dependencies (`ready` tag). Every options class uses `ValidateOnStart()` (refusing startup on missing required config), and the DI container uses `ValidateOnBuild = true` and `ValidateScopes = true`.

## 11. Running & Verifying (Fresh Clone)
1. Clone the repository into a fresh folder and run `dotnet restore && dotnet build`.
2. Provide required configuration/secrets via environment variables or `dotnet user-secrets` (for example `RequiredSettings__ServiceName=OrdersApi` and `Ai__ApiKey` when enabling live AI).
3. Start the API (`dotnet run`) and run the Newman regression suite twice against an untouched database (`docs/api-tests.html` and `docs/openapi.json` generated `2026-12-14`).

## 12. Known Limitations
- In-memory stores, queues, and single-instance SignalR group state are suitable for single-node development/demos; multi-node production deployments require a persistent database/outbox, durable queue/dead-letter storage, and a SignalR backplane.
