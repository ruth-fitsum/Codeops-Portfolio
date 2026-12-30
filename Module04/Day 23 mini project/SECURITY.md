# SECURITY.md

## 1. Threat Model & Scope
Protects the outpatient clinic scheduling and consultation API (`Patient`, `Nurse`, `Doctor` roles) against unauthenticated access, privilege self-escalation, cross-patient record exposure/mutation (IDOR/BOLA), and conflicting state transitions.

## 2. Authentication & Token Lifecycle
`AuthController` implements `register`, `login`, `refresh` (with single-use token rotation), and `logout` (revocation). Passwords are hashed and verified with ASP.NET Core `PasswordHasher<User>`, and `FallbackPolicy` requires an authenticated user unless explicitly marked `[AllowAnonymous]`.

## 3. Role & Ownership Authorization
Coarse role permissions use `[Authorize(Roles = ...)]`, while owner/staff access on slots, appointments, and consultation notes is enforced in `ClinicAccessService` and `ResourceOwnershipAuthorizationHandler`, returning `Forbid()` (`403`) rather than `Unauthorized()` (`401`) on unauthorized access.

## 4. Input & Identity Hardening
No request DTO binds a `Role` property, and no controller action accepts a client-supplied `userId` parameter; caller identity and role are read strictly from authenticated claims.

## 5. Error & Concurrency Handling
Domain failures return named `Errors.*` codes mapped via `ToResponse()` with a `TraceId`, and concurrent slot booking or illegal state transitions return `409 Conflict`.

## 6. Secret Management & Git Hygiene
No passwords, signing keys, or secrets are committed in source files or git history; runtime credentials and keys belong in environment variables or user secrets.

## 7. Security Verification Pass
The six-area security pass verifies unauthenticated rejection (`401`), registration role lock, cross-patient `403` isolation, staff/patient role boundaries, input validation (`400`), and secret-free repository hygiene via `requests/security-pass.http`.

## 8. Known Limitations
In-memory storage, sample bearer token formatting, and local development configuration are not production-ready; deploying to production requires persistent storage, signed JWT issuance/validation with issuer/audience/expiration checks, HTTPS/HSTS enforcement, and audited secret management.
