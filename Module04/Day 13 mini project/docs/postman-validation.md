# Postman Validation Record — Day 10 Mini Project

**Status:** Prepared for local execution; not run in the packaging environment.

## Import

1. Import `docs/openapi.json` into Postman using **Import → File**. It is OpenAPI 3.0.1 and contains a local `servers` URL, so no edits to the source document are needed.
2. Also import `docs/postman/AddisEats-Day10-MiniProject.postman_collection.json` if you prefer the curated request collection.
3. Start the API at `http://localhost:5080`.

## Expected checks

| Check | Expected result | Actual result | Notes |
|---|---|---|---|
| List restaurants | 200 with paginated restaurant DTOs | Not run | |
| Get restaurant 1 | 200 with `RestaurantDto` | Not run | |
| Get restaurant menu | 200 with paginated menu DTOs | Not run | |
| Get order 1 | 200 with `OrderDto` | Not run | |
| Get missing order | 404 with `ApiProblemDetails` and `traceId` | Not run | |
| Create order | 201 with `OrderDto` | Not run | Uses synthetic example data |
| Update order status | 204 with no body | Not run | |
| Admin without key | 401 with `ApiProblemDetails` | Not run | Expected middleware short-circuit |
| Admin with local key | 200 with `AdminDashboardResponse` | Not run | Set `AdminApiKey` in environment; do not commit a real key |
| Correlation ID | Same safe ID in response header, timing log and service log | Not run | Use `day10-mini-project-001` |
| Privacy scan | No PII, address, token, or request body in logs | Not run | Review at least one hour of logs |

## Failure log

Record any failure exactly as observed; do not mark an endpoint successful merely because it appears in Swagger.

| Endpoint / request | Actual status | Failure or response detail | Root cause / fix |
|---|---:|---|---|
| _Fill after running Postman_ | | | |

## Runtime evidence

- .NET SDK version: `________________`
- Build result: `________________`
- Postman run date: `________________`
- One-hour log review completed by: `________________`
- Privacy findings and fixes: `________________`
- Swagger screenshot path: `docs/swagger-grouped.png` (capture locally; no screenshot is fabricated in this archive)
