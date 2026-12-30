# API Contract and Documentation Guide

## API identity

- Title: **Addis Eats API**
- Version: `v1`
- Base URL for local Postman testing: `http://localhost:5080`
- Swagger UI (Development): `/swagger`
- OpenAPI document: `/swagger/v1/swagger.json`

## Endpoint and response matrix

| Method | Endpoint | Success | Documented error responses |
|---|---|---:|---|
| GET | `/api/v1/restaurants` | 200 `CollectionResponse<RestaurantDto>` | 400, 500 `ApiProblemDetails` |
| GET | `/api/v1/restaurants/{id}` | 200 `RestaurantDto` | 404, 500 `ApiProblemDetails` |
| GET | `/api/v1/restaurants/{id}/menus` | 200 `CollectionResponse<MenuItemDto>` | 400, 404, 500 `ApiProblemDetails` |
| GET | `/api/v1/orders/{id}` | 200 `OrderDto` | 404, 500 `ApiProblemDetails` |
| POST | `/api/v1/orders` | 201 `OrderDto` | 400, 404, 500 `ApiProblemDetails` |
| PATCH | `/api/v1/orders/{id}` | 204 no response body | 400, 404, 409, 500 `ApiProblemDetails` |
| GET | `/admin/dashboard` | 200 `AdminDashboardResponse` | 401, 500 `ApiProblemDetails` |

The `500` response represents the global exception middleware's standardized error response. The admin `401` is produced by the API-key middleware before the controller action executes.

## Six documentation artifacts

1. `README.md` — setup, pipeline, logging policy summary, and verification steps.
2. `docs/logging-policy.md` — enforceable structured logging and privacy policy.
3. XML documentation generated at build time as `bin/.../AddisEats.Api.xml` and included in Swagger.
4. `docs/api-contract.md` — endpoint/status/body matrix and API identity.
5. `docs/openapi.json` — OpenAPI 3.0.1 contract snapshot for import into Postman.
6. `docs/postman/AddisEats-Day10-MiniProject.postman_collection.json` plus `docs/postman-validation.md` — ready-to-import requests and a results record.

DTO property examples are applied by `DtoExamplesSchemaFilter` and the Create Order request schema includes a complete Addis example. Examples are synthetic training data, not real customer records.
