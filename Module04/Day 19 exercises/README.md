# Day 19 — API Regression Testing with Postman & Newman

## Running the Regression Suite
Run `npx newman run postman/regression.postman_collection.json -e postman/local.postman_environment.json --env-var "TEST_PASSWORD=$TEST_PASSWORD" -r cli,htmlextra --reporter-htmlextra-export docs/regression-report.html` (or use `scripts/run-regression.ps1` / `scripts/run-regression.sh`).

## OpenAPI Import & Un-generated Items (Exercise 1)
- Imported `docs/openapi.json` into numbered folders aligned to API controllers (`01 - Orders`, `02 - Menus & Deliveries`, `03 - Complaints`).
- **Items OpenAPI import could not generate:**
  - SignalR hub `/hubs/orders` (`Watch` / `Unwatch` RPC invocations and server-push `OrderStatusChanged` events, which live outside HTTP OpenAPI paths).
  - Pre-request dynamic unique user seeding, cross-user token switching, and idempotent back-to-back Newman execution assertions.
  - Intentional negative/fault-injection test cases (returning an entity instead of a DTO on list endpoints to verify `additionalProperties: false` fails).

## Repeatability & Idempotency Note (Exercise 7)
- Running Newman twice in a row against the same database without resetting DB state succeeds when the setup pre-request script generates a unique email/identifier per run (`run-${Date.now()}-${Math.random().toString(36).slice(2,7)}`) and assertions avoid brittle hard-coded sequence IDs.
