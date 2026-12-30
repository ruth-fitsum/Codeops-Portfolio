# Day 24 Mini Project — Hardened Clinic Scheduling API

## 1. Overview
A hardened ASP.NET Core 8 Web API for outpatient clinic appointment booking, status transitions, and consultation notes, built with atomic slot concurrency protection, graceful degradation, non-blocking background audit queuing, Swagger bearer authorization, and automated verification.

## 2. Architecture & Request Pipeline
Requests flow through `UseAuthentication()`, `UseAuthorization()`, and `MapControllers()`, with services registered in DI (`ClinicStoreAndConcurrencyGuard`, `ISlotConcurrencyGuard`, `FakeBackgroundAuditService`, `IBackgroundAuditQueue`).

## 3. Domain & State Transitions
Appointments transition through `Booked -> CheckedIn -> Triaged -> Completed` (plus `Cancelled`), while consultation notes attach once to a `Completed` appointment.

## 4. Concurrency Guard & Degradation Path (90-Second Demo)
`ISlotConcurrencyGuard` enforces atomic per-slot locking so concurrent bookings on the same slot yield one `201 Created` and one `409 Conflict`. When `FeatureFlags:AtomicConcurrencyGuardEnabled` is set to `false`, booking degrades cleanly (`guardDegraded = true`) so all core endpoints continue working.

## 5. Background Infrastructure Feature (`IBackgroundAuditQueue`)
`FakeBackgroundAuditService` is the default fake implementation behind `IBackgroundAuditQueue`, toggled via `FeatureFlags:BackgroundAuditEnabled`, and enqueues non-blocking items onto a bounded channel with zero I/O or blocking work on the request thread.

## 6. Logging & Data Hygiene
Structured logs record only `Action`, `ActorId`, and `TargetId`—never bearer tokens, passwords, user emails, or clinical note text.

## 7. Swagger UI & OpenAPI Specification
Swagger UI tags endpoints under `Appointments`, provides request examples, enables the `Bearer` **Authorize** button (`<userId>:<Role>`, e.g., `1:Patient` or `5:Doctor`), documents `201`/`200`, `401`, `403`, `404`, and `409` responses, and exports `docs/openapi.json` last.

## 8. Twelve-Scenario Suite & HTML Report
`postman/day24-twelve-scenarios.postman_collection.json` defines the twelve scenarios, verified passing twice in a row with `docs/api-tests.html` generated on `2026-12-14` (and exiting non-zero if assertions fail).

## 9. Degradation Matrix (Observed Drill)
| Mechanism / Flag | Drill Condition | Observed Endpoint Behavior | Internal / Background Behavior |
| :--- | :--- | :--- | :--- |
| `ISlotConcurrencyGuard` (`AtomicConcurrencyGuardEnabled = true`) | Concurrent booking on same slot | First gets `201 Created`, second gets `409 Conflict` | Per-slot lock blocks duplicate reservation |
| `ISlotConcurrencyGuard` (`AtomicConcurrencyGuardEnabled = false`) | Guard flag switched off | Booking still succeeds (`201 Created`, `guardDegraded = true`); status & note routes remain active | Skips atomic lock and marks slot booked without crashing |
| `IBackgroundAuditQueue` (`BackgroundAuditEnabled = false`) | Background audit flag switched off | Booking, transition, and note endpoints return normal `201`/`200` responses | Skips enqueueing with zero request-thread impact |

## 10. Running from a Fresh Clone (Zero Pre-Configuration Required)
1. Clone into an empty folder.
2. Run `dotnet restore && dotnet build`.
3. Run `dotnet run` (all defaults work out of the box with nothing configured).
4. Open `/swagger` or run the twelve-scenario collection against the running base URL.

## 11. Known Limitations
- In-memory store and per-process lock are bound to a single process instance and do not persist across restarts or scale across multiple API nodes; in production, use a relational database with unique constraints, transactions, and row-version concurrency checks.
- `FakeBackgroundAuditService` holds transient in-memory events rather than a durable audit log; in production, persist audit events to a durable store or append-only audit pipeline.
- `DemoBearerAuthHandler` accepts `<userId>:<Role>` tokens for local testing; in production, validate cryptographically signed JWTs with issuer, audience, and expiration checks.

## 12. Verification Summary
- Hard thing verified with degradation path; toggleable background audit queue off-request; zero token/PII logs; Swagger Authorize + `docs/openapi.json` exported last; twelve-scenario suite passed twice with `docs/api-tests.html` (`2026-12-14`).
