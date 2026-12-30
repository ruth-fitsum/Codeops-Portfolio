# Day 25 Capstone — Outpatient Clinic Scheduling & Consultation API

## 1. Overview
Complete ASP.NET Core 8 Web API capstone implementing identity and refresh token rotation, role and ownership authorization, atomic slot concurrency with a degradation path, an off-request background audit queue with a feature flag, clean structured logging, Swagger bearer authentication, and automated verification.

## 2. Architecture & Request Pipeline
`Program.cs` registers `CapstoneClinicStore`, `ISlotConcurrencyGuard`, `FakeBackgroundAuditService`, `IBackgroundAuditQueue`, `IAuthService`, and `IClinicCapstoneService`, configures `FallbackPolicy`, and runs `UseHttpsRedirection()`, `UseAuthentication()`, `UseAuthorization()`, and `MapControllers()`.

## 3. Domain & Workflow Rules
Entities (`User`, `TimeSlot`, `Appointment`, `ConsultationNote`, `RefreshTokenRecord`, `AuditEventItem`) stay pure without framework attributes or navigation collections; appointments move through `Booked -> CheckedIn -> Triaged -> Completed` (plus `Cancelled`), and notes attach once to `Completed` appointments.

## 4. Identity, Roles & Ownership Enforcement
Passwords are hashed with `PasswordHasher<User>`, no request DTO carries a `Role`, no controller accepts a user ID parameter, cross-patient access returns `403 Forbidden` via `Forbid()`, and `401`/`403` responses are documented on protected actions.

## 5. Concurrency Guard & Degradation Path (90-Second Demo)
`ISlotConcurrencyGuard` enforces atomic slot acquisition so competing bookings yield `201 Created` and `409 Conflict`; setting `FeatureFlags:AtomicConcurrencyGuardEnabled = false` degrades cleanly (`guardDegraded = true`) while keeping core endpoints operational.

## 6. Background Infrastructure Feature (`IBackgroundAuditQueue`)
`FakeBackgroundAuditService` is the default fake implementation behind `IBackgroundAuditQueue`, toggled by `FeatureFlags:BackgroundAuditEnabled`, and enqueues non-blocking items onto a bounded channel with zero work on the request thread.

## 7. Logging & Data Hygiene
Structured logs record only `Action`, `ActorId`, and `TargetId`—never bearer tokens, passwords, emails, or clinical note text.

## 8. Swagger UI & OpenAPI Specification
Swagger UI groups routes by tag (`Auth`, `Slots`, `Appointments`), includes request examples, enables the `Bearer` **Authorize** button, documents failure codes, and exports `docs/openapi.json` last.

## 9. Twelve-Scenario Suite & HTML Report
`postman/day25-twelve-scenarios.postman_collection.json` defines the twelve scenarios, verified passing twice in a row with `docs/api-tests.html` generated on `2026-12-14` (and exiting non-zero on failure).

## 10. Degradation Matrix (Observed Drill)
| Mechanism / Flag | Drill Condition | Observed Endpoint Behavior | Internal / Background Behavior |
| :--- | :--- | :--- | :--- |
| `ISlotConcurrencyGuard` (`AtomicConcurrencyGuardEnabled = true`) | Competing booking on same slot | First gets `201 Created`, second gets `409 Conflict` | Per-slot lock prevents duplicate booking |
| `ISlotConcurrencyGuard` (`AtomicConcurrencyGuardEnabled = false`) | Guard flag turned off | Booking succeeds (`201 Created`, `guardDegraded = true`); status & note routes remain active | Skips atomic lock cleanly without crashing |
| `IBackgroundAuditQueue` (`BackgroundAuditEnabled = false`) | Background audit flag turned off | Endpoints return standard `201`/`200`/`403`/`409` responses | Skips enqueueing with zero request-thread impact |

## 11. Running from a Fresh Clone (Zero Pre-Configuration Required)
1. Clone into an empty folder.
2. Run `dotnet restore && dotnet build`.
3. Run `dotnet run` (defaults work out of the box with nothing configured).
4. Open `/swagger` or run the twelve-scenario suite against the running base URL.

## 12. Known Limitations
- In-memory store and single-process lock do not persist across restarts or scale across multiple API instances; use a relational database with unique constraints, transactions, and row-version concurrency in production.
- `FakeBackgroundAuditService` uses an in-memory bounded channel without durable storage; persist audit events to a durable store or append-only audit pipeline in production.
- Local bearer token parsing (`clinic-jwt.{userId}.{Role}` or `<userId>:<Role>`) is for local/Swagger testing; validate cryptographically signed JWTs with issuer, audience, and expiration checks in production.
