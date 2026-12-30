# Day 20 — Audit, Hardening, Failure Drills & Health Probes

## Degradation Matrix (Exercise 7)
| Dependency / Subsystem | Failure Mode | Customer-Facing Behavior | Background / Internal Behavior |
| :--- | :--- | :--- | :--- |
| Mail server / SMTP / `.eml` outbox | Timeout or transient send failure | Order placement still succeeds (`201`/`202`); no request waits on email | Retries with exponential backoff up to cap with idempotency key; records dead-letter on exhaustion |
| AI classification provider | Timeout, `5xx`, invalid JSON, or `Ai:Enabled = false` | Complaint is still saved and returns `201 Created` immediately; flow unchanged | Coerces unusable/invented output to `Other`; never caches failures; logs token counts only |
| File storage (uploads / outbox / sweeper) | Disk write error or missing file | Read endpoints return proper status/cache headers; uploads fail cleanly with error code | Orphaned-file sweeper runs hourly with `stoppingToken` and logs errors without crashing host |
| SignalR hub / multi-instance | Socket drop or multiple API nodes | Client auto-reconnects, re-joins order group, and refetches authoritative state via HTTP | Backplane required across instances so group broadcasts reach all connected nodes |

## Health Endpoints
- `GET /health/live` — Liveness probe: returns `200 OK` if the process is responsive (no external dependency checks).
- `GET /health/ready` — Readiness probe: checks only **hard** dependencies required to serve traffic (database/core store connectivity); soft/optional dependencies (such as AI classification or non-critical notification channels) degrade gracefully without failing readiness.

## Priority Triage & Drill Findings Summary
- **Priority Band 1 (Security & Auth/Data Exposure):** Enforce resource authorization on every protected read/write/hub action and keep secrets out of source/config.
- **Priority Band 2 (Correctness & Data Integrity):** Wire all domain event handlers, pass `stoppingToken` to delays/calls, use atomic/concurrent state in singletons, and remove `.Result`/`.Wait()`.
- **Priority Band 3 (Resilience & Degradation):** Enforce explicit timeouts, bounded queues, validation/coercion to `Other`, dead-lettering, and split liveness/readiness checks.
- **Priority Band 4 (Operability & Documentation):** Keep `docs/AUDIT.md`, `README.md`, `SECURITY.md`, error catalogue, and Newman regression suite + HTML report in sync.
- **Middleware Order Note (`UseCors` after `UseAuthentication`):** Moving `UseCors` after `UseAuthentication` can break preflight (`OPTIONS`) requests that lack an `Authorization` header when CORS needs to respond before authentication challenges.
- **Options & DI Validation (`ValidateOnStart`, `ValidateOnBuild`, `ValidateScopes`):** Surfaces missing/invalid configuration values at startup and catches captive scoped dependencies or unregistered services during container build/scope creation.
- **Fresh Clone Checklist:** Clone into a clean directory, restore/build, set required environment/user-secret values (`TEST_PASSWORD`, `Ai:ApiKey`), start the API, and run the Newman regression suite twice against an untouched database.
