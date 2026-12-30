# SECURITY.md

## 1. Threat Model & Scope
Protects outpatient clinic scheduling (`Slots`, `Appointments`, `ConsultationNote`, `Auth`) across `Patient`, `Nurse`, and `Doctor` roles against unauthenticated access, privilege self-escalation, cross-patient record access (`403 Forbidden`), and invalid/conflicting state transitions (`409 Conflict`).

## 2. Authentication & Token Lifecycle
`AuthController` exposes `register`, `login`, `refresh` (with single-use rotation), and `logout` (revocation), hashes passwords via `PasswordHasher<User>`, and enforces a `FallbackPolicy` requiring authentication unless `[AllowAnonymous]` is explicitly applied.

## 3. Role & Ownership Authorization
Coarse role checks use `[Authorize(Roles = ...)]`, ownership/staff rules are enforced in `ClinicCapstoneService`, and unauthorized actions return `Forbid()` (`403`) rather than `Unauthorized()` (`401`).

## 4. Input & Identity Hardening
No request DTO binds a `Role` property, no controller action accepts a client `userId` parameter, and caller identity/role are read strictly from authenticated token claims.

## 5. Error & Concurrency Handling
Domain failures map through `ToResponse()` with `TraceId`, `ISlotConcurrencyGuard` serializes slot booking, and invalid state transitions or duplicate notes return `409 Conflict`.

## 6. Secret Management & Git Hygiene
No secrets, credentials, or signing keys are committed in source files or git history; runtime secrets belong in environment variables or user secrets.

## 7. Security Verification Pass
Verifies `401` on missing credentials, `403` on cross-patient and wrong-role access, `409` on duplicate/illegal transitions, and clean logs free of tokens or personal data.

## 8. Known Limitations
In-memory state, simplified local bearer parsing, and local development configuration are not production-ready; production requires a relational database with transactions/row-versioning, signed JWT validation, HTTPS/HSTS, and secret management.
