# Addis Eats API — Day 7 Exercises

Day 7 documents the API contract, improves resource naming, defines error semantics, compares API styles, and rejects unknown query parameters.

## 1. Complete route table

The table lists the success response and the failure responses that are part of this API contract. Framework-level failures are included where they can occur: unsupported methods (`405`), unsupported request media types (`415`), and unexpected server errors (`500`). Authentication is not implemented in this learning API, so it does not currently return `401` or `403`.

| Method | Path | Purpose | Success | Failure codes and conditions |
|---|---|---|---:|---|
| GET | `/api/v1/restaurants` | Search and page through restaurants | `200` | `400` invalid query value, invalid pagination, or unknown query parameter; `405` unsupported method; `500` unexpected server error |
| GET | `/api/v1/restaurants/{id:int}` | Retrieve one restaurant by numeric ID | `200` | `400` unknown query parameter; `404` restaurant does not exist or a non-integer ID fails the `:int` route constraint; `405`; `500` |
| GET | `/api/v1/restaurants/{id:int}/menu` | Retrieve a restaurant's paged menu | `200` | `400` invalid `page`/`limit`, malformed query value, or unknown query parameter; `404` restaurant does not exist or ID fails route constraint; `405`; `500` |
| GET | `/api/v1/orders/{id:int}` | Retrieve one order by numeric ID | `200` | `400` unknown query parameter; `404` order does not exist or ID fails route constraint; `405`; `500` |
| POST | `/api/v1/orders` | Create an order | `201` with `Location` | `400` invalid/missing request fields or unknown restaurant; `405`; `415` unsupported request content type; `500` |
| PATCH | `/api/v1/orders/{id:int}/status` | Change an existing order's status | `200` | `400` invalid/missing status or unknown query parameter; `404` order does not exist or ID fails route constraint; `405`; `415` unsupported request content type; `500` |

`405` means the path exists but the HTTP method is not supported for it. `415` applies to body-writing endpoints when the request media type is not supported. `500` is the generic unexpected-failure response; implementation should log details and avoid exposing stack traces. A route constraint mismatch is a routing `404`, not a model-binding `400`.

## 2. Path-segment classification

| Path segment | Classification | Reason |
|---|---|---|
| `api` | Versioning/namespace segment | API namespace, not a resource identifier or filter |
| `v1` | Version segment | Selects the API contract version |
| `restaurants` | Resource collection | Names the restaurant collection |
| `{id:int}` after `restaurants` | Identifier | Selects one restaurant by numeric ID |
| `menu` after a restaurant ID | Related resource | Names the restaurant's menu collection; it is not a filter |
| `orders` | Resource collection | Names the order collection |
| `{id:int}` after `orders` | Identifier | Selects one order by numeric ID |
| `status` after an order ID | Related resource | Names the order's status sub-resource |

No filter belongs in a path segment. Filters and pagination belong in the query string, for example `GET /api/v1/restaurants?areas=Bole&areas=Piassa&maxFeeEtb=45&page=1&limit=10`.

**Changes made:** No path segment needed moving. The API already places restaurant area, maximum delivery fee, page, and limit in query parameters. Numeric IDs are path identifiers and use the `:int` route constraint. The `menu` and `status` segments name related resources rather than actions.

## 3. Verb audit and route alternatives

A verb audit of the actual route paths found **no action verbs**. `restaurants`, `orders`, `menu`, and `status` are resource nouns; `api` and `v1` are namespace/version segments; `{id:int}` is an identifier. Controller method names such as `GetAll`, `GetOne`, `Create`, and `UpdateStatus` are implementation names and are not exposed in the URL.

For comparison, if the API had exposed actions in paths, the following three common resource-oriented rewrites would be considered:

| Verb-style path to avoid | HTTP method on the resource | Related-resource approach | State/sub-resource approach | Chosen design |
|---|---|---|---|---|
| `GET /getRestaurants` | `GET /restaurants` | `GET /restaurant-catalog` | `GET /restaurants?area=Bole` | `GET /restaurants` — the HTTP method expresses retrieval and the noun identifies the collection. |
| `POST /createOrder` | `POST /orders` | `POST /customers/{customerId}/orders` | `POST /order-submissions` | `POST /orders` — creation adds a member to the orders collection. |
| `POST /cancelOrder/{id}` | `DELETE /orders/{id}` (only if cancellation means deletion) | `POST /orders/{id}/cancellations` | `PATCH /orders/{id}` with status `Cancelled` | `PATCH /orders/{id}/status` — cancellation is a state change, not deletion, and the existing API models status explicitly. |

The table illustrates design options; these three hypothetical verb routes are not present in the current API. For the course's exact three approaches, align the labels with the wording used in Part 2 of the class notes.

## 4. Error catalogue

Errors use a stable machine-readable `code` and a short human-readable `message`. Clients should branch on `code`, not parse the message text.

| Error code | HTTP status | Message |
|---|---:|---|
| `VALIDATION_ERROR` | `400 Bad Request` | One or more request values are invalid. |
| `UNKNOWN_QUERY_PARAMETER` | `400 Bad Request` | The request contains a query parameter that this endpoint does not support. |
| `RESTAURANT_NOT_FOUND` | `404 Not Found` | The requested restaurant was not found. |
| `ORDER_NOT_FOUND` | `404 Not Found` | The requested order was not found. |
| `UNSUPPORTED_MEDIA_TYPE` | `415 Unsupported Media Type` | The request content type is not supported by this endpoint. |
| `UNAUTHENTICATED` | `401 Unauthorized` | Authentication is required to access this resource. |
| `FORBIDDEN` | `403 Forbidden` | You do not have permission to perform this operation. |
| `ORDER_STATE_CONFLICT` | `409 Conflict` | The requested order status change is not allowed from the current state. |
| `ORDER_ALREADY_DELIVERED` | `409 Conflict` | A delivered order cannot be cancelled. |
| `INTERNAL_ERROR` | `500 Internal Server Error` | An unexpected error occurred. Please try again later. |

The current learning API implements the query-parameter error as an ASP.NET `ProblemDetails` response and returns simple message bodies for several existing controller errors. The catalogue defines the target public contract; a later exercise can standardize every controller error to one `{ code, message }` envelope or RFC Problem Details extension.

## 5. Status-code decisions

1. **Search returns no rows — `200 OK`.** The search request succeeded; an empty `items` array is a valid result, not a missing endpoint or failed request.
2. **Cancelling an order that is already delivered — `409 Conflict`.** The order exists, but its current state conflicts with the requested transition.
3. **Negative ETB total — `400 Bad Request`.** The client supplied a value that violates the request's business validation rules.
4. **A valid courier token attempts to edit a menu — `403 Forbidden`.** The caller is authenticated, but their role does not grant menu-edit permission. `401` would mean the token is missing, invalid, or expired.

## 6. Rewrite the twelve class-handout routes

**Pending the class handout.** The twelve original route strings are not present in the project files available for this exercise. Paste or upload the list and I will rewrite each route and identify its exact naming-rule violation. I have not fabricated twelve original routes.

Use these checks on every original route:
- Resource paths use nouns, not action verbs.
- Collection names are plural (`restaurants`, `orders`, `menu-items`).
- Use lowercase path segments and kebab-case for multiword resource names.
- Put resource identifiers in path segments (`/orders/{id:int}`).
- Put filters, search terms, sorting, and pagination in query parameters.
- Use HTTP methods to express operations rather than adding `get`, `create`, `update`, or `delete` to paths.
- Nest a sub-resource only when it has a meaningful relationship to its parent.

## 7. REST, GraphQL, or gRPC

- **Public mobile API — REST.** REST uses familiar HTTP methods, resource URLs, and standard status codes, making it easy for mobile clients to consume and debug. It is widely supported by HTTP tooling and works well with caching and API gateways.
- **Internal service-to-service call — gRPC.** gRPC provides strongly typed contracts through Protocol Buffers and efficient binary communication. It is a strong fit for controlled internal services that need low-latency calls and generated client/server code.
- **Dashboard needing six resources on one screen — GraphQL.** GraphQL lets the dashboard request the exact fields it needs across related resources in one query. This can reduce over-fetching and multiple round trips, although query complexity and authorization need careful control.

## 8. Unknown query-parameter policy

**Decision: reject unknown query parameters with `400 Bad Request`.** Silently ignoring misspelled filters can make a client believe a filter was applied when it was not. Strict rejection makes mistakes visible and keeps the API contract explicit.

The global `RejectUnknownQueryParametersFilter` checks the query parameters declared by the selected controller action. For a complex `[FromQuery]` object, it allows that object's public properties; for scalar `[FromQuery]` parameters, it allows the declared parameter name. Any other key returns `400` with a `ProblemDetails` response naming the unsupported key(s).

Examples:

```http
GET /api/v1/restaurants?area=Bole&page=1&limit=5
```

Accepted.

```http
GET /api/v1/restaurants?are=Bole
```

Rejected with `400 Bad Request` because `are` is not a declared query parameter. The correct key is `area` or repeated `areas`.

```http
GET /api/v1/orders/1?debug=true
```

Rejected with `400 Bad Request` because this endpoint declares no query parameters.

## Run and verify

```bash
dotnet restore
dotnet build
dotnet run
```

Open Swagger at the URL printed by the application. Update `@AddisEats.Api_HostAddress` in `AddisEats.Api.http` if the local port differs.

The `.http` file includes valid and invalid query examples. Confirm that an unknown query key returns `400`, while a valid empty search returns `200` with an empty collection envelope.

## Project structure

```text
AddisEats.Api/
├── Controllers/
├── DTOs/
├── Filters/
│   └── RejectUnknownQueryParametersFilter.cs
├── Models/
├── Services/
├── AddisEats.Api.http
├── Program.cs
├── appsettings.json
└── AddisEats.Api.csproj
```
