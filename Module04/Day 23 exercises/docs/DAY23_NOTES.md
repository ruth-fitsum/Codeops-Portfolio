# Day 23 Exercises — Notes & Findings

1. **Auth Endpoints & Login Check:** Built `User` and the four auth endpoints (`register`, `login`, `refresh`, `logout`); seeded login succeeds (`200`) and a wrong password returns `401`.
2. **Registration Role Binding:** Removed `Role` from `RegisterRequest` and forced `"Patient"` on registration so attempting to register as staff cannot elevate privileges.
3. **Unauthenticated Coverage Pass:** Protected endpoints require authentication and return `401` when called without valid credentials.
4. **User-ID Parameter Removal:** Removed client-supplied `userId` parameters from controllers so callers cannot spoof another user's ID in a request payload or query string.
5. **Cross-Patient Read & Cancel:** A second patient reading or cancelling the first patient's appointment is rejected with `403 Forbidden` on both actions.
6. **Handler/Service Registration Drill:** Deliberately unregistering `IAppointmentAccessService` causes DI resolution to fail on protected requests until re-registered.
7. **Six-Area Security Pass:** Verified auth (`401`), role/self-elevation protection, ownership/IDOR (`403`), input validation (`400`), error/trace consistency, and secret handling via `requests/day23-auth-security.http`.
8. **Git History Secret Scan & `SECURITY.md`:** Audited git history for hardcoded secrets/keys and documented controls and known limitations in `SECURITY.md`.
