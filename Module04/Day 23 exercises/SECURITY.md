# Security Policy & Known Limitations (`SECURITY.md`)

## Security Controls
- **Authentication & Role Assignment:** `User` stores salted/hashed credentials and a server-assigned role; `RegisterRequest` omits `Role` so callers cannot self-register as `Nurse` or `Doctor`, and invalid login credentials return `401 Unauthorized`.
- **Caller Identity & Resource Authorization:** Controllers do not accept client-supplied `userId` parameters; caller identity is derived from authenticated claims, and cross-account reads or cancellations by another patient return `403 Forbidden`.
- **Service Registration & Fail-Closed Defaults:** Protected endpoints require authentication (`[Authorize]`), and unregistering a required handler/service fails cleanly rather than bypassing authorization or invariants.
- **Secret Hygiene:** Passwords, signing keys, and API secrets are supplied via environment variables or local secret stores rather than committed in source files or git history.

## Known Limitations
- In-memory token/session state and sample placeholder bearer strings are intended for local development and testing; production deployments must use a persistent database, asymmetric/HMAC JWT signing with configured issuer/audience/lifetime, token revocation persistence, and HTTPS/HSTS enforcement.
