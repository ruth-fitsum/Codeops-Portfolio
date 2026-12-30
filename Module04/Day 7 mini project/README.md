# Addis Eats API — Day 7 Mini Project

## Purpose

Day 7 adds no new business features. It aligns the existing restaurant and order API with one published contract: resource-oriented routes, predictable status codes, bounded collections, and one error-response format.

## API design rules

1. Resource path segments are lowercase plural nouns. Multiword resource names use kebab-case (for example, `/menu-items`). `api` and `v1` are reserved namespace/version segments.
2. IDs identify resources in the path; filters and pagination belong in the query string.
3. Resource nesting is limited to one child collection: `/restaurants/{id}/menus`. No route nests a third resource level.
4. HTTP methods express the operation. No action verb appears in a path. `PATCH /orders/{id}` updates the order's mutable fields, including its status; the request body identifies the field to change. No named-verb route is required.
5. `200` means a successful read with a representation, `201` means a resource was created and includes `Location`, and `204` means the update succeeded with no response body.
6. Client-caused errors are 4xx. Unexpected server failures are 5xx. Validation and lookup failures must never be reported as 500.
7. Every error response uses `ApiProblemDetails` with the same fields: `type`, `title`, `status`, `detail`, `instance`, and `code`.
8. Every collection is paginated. `limit` defaults per endpoint and cannot exceed 50.

## Route table

The failure column lists every documented failure class for each route. `404` includes both an unknown resource and a non-integer identifier failing the `{id:int}` constraint (the latter is surfaced by routing). `405` and `415` are converted to the common Problem Details body by status-code middleware. `500` is reserved for unexpected server failures only. This learning API has no authentication/authorization layer, so `401` and `403` are not currently emitted.

| Method | Path | Purpose | Success | Failure codes and conditions |
|---|---|---|---:|---|
| GET | `/api/v1/restaurants` | Search and page restaurants | `200` with collection envelope | `400 VALIDATION_ERROR` invalid page/limit/max fee; `400 UNKNOWN_QUERY_PARAMETER` unknown query key; `405 METHOD_NOT_ALLOWED`; `500 INTERNAL_ERROR` unexpected server failure |
| GET | `/api/v1/restaurants/{id:int}` | Retrieve one restaurant | `200` with restaurant | `400 UNKNOWN_QUERY_PARAMETER`; `404 RESTAURANT_NOT_FOUND` or invalid ID route constraint; `405 METHOD_NOT_ALLOWED`; `500 INTERNAL_ERROR` |
| GET | `/api/v1/restaurants/{id:int}/menus` | Retrieve a restaurant's paged menus | `200` with collection envelope, including empty `items` | `400 VALIDATION_ERROR` invalid page/limit; `400 UNKNOWN_QUERY_PARAMETER`; `404 RESTAURANT_NOT_FOUND` or invalid ID route constraint; `405 METHOD_NOT_ALLOWED`; `500 INTERNAL_ERROR` |
| GET | `/api/v1/orders/{id:int}` | Retrieve one order | `200` with order | `400 UNKNOWN_QUERY_PARAMETER`; `404 ORDER_NOT_FOUND` or invalid ID route constraint; `405 METHOD_NOT_ALLOWED`; `500 INTERNAL_ERROR` |
| POST | `/api/v1/orders` | Create an order | `201` with order and `Location` header | `400 VALIDATION_ERROR` missing/invalid fields or negative/zero total; `400 UNKNOWN_QUERY_PARAMETER`; `404 RESTAURANT_NOT_FOUND`; `405 METHOD_NOT_ALLOWED`; `415 UNSUPPORTED_MEDIA_TYPE`; `500 INTERNAL_ERROR` |
| PATCH | `/api/v1/orders/{id:int}` | Update order status | `204` with no body | `400 VALIDATION_ERROR` invalid status/body; `400 UNKNOWN_QUERY_PARAMETER`; `404 ORDER_NOT_FOUND` or invalid ID route constraint; `405 METHOD_NOT_ALLOWED`; `409 ORDER_ALREADY_DELIVERED`; `415 UNSUPPORTED_MEDIA_TYPE`; `500 INTERNAL_ERROR` |

### Path segment classification

| Segment | Meaning |
|---|---|
| `api` | API namespace |
| `v1` | API version |
| `restaurants`, `orders`, `menus` | Plural resource collection names |
| `{id:int}` | Resource identifier; never a filter |

All filters are query parameters, e.g. `GET /api/v1/restaurants?areas=Bole&areas=Piassa&maxFeeEtb=45&page=1&limit=10`. There are no verb segments. The old singular `/menu` segment was changed to plural `/menus`; the old `/orders/{id}/status` route was collapsed to `/orders/{id}` because status is an order field, not a separate collection resource. Nesting is at most `restaurants/{id}/menus`.

## Status-code contract

- `200 OK`: successful GET with a response representation. A search with no matches still returns `200` and an empty collection envelope.
- `201 Created`: successful POST. The response contains the created order and a `Location` header pointing to `GET /api/v1/orders/{id}`.
- `204 No Content`: successful PATCH. There is intentionally no response body.
- `400 Bad Request`: caller supplied invalid fields, invalid query values, or unknown query parameters.
- `404 Not Found`: resource does not exist or route identifier does not satisfy the integer constraint.
- `409 Conflict`: requested order state change conflicts with current state (a delivered order cannot be cancelled).
- `405 Method Not Allowed`: route exists but does not support the selected method.
- `415 Unsupported Media Type`: unsupported request content type.
- `500 Internal Server Error`: unexpected server fault only; never use for invalid client input.

## Standard error response

Every 4xx/5xx response uses the same Problem Details JSON shape. The `code` property is the stable machine-readable identifier; clients should not parse the human-readable `detail` string.

```json
{
  "type": "about:blank",
  "title": "Request validation failed",
  "status": 400,
  "detail": "Limit must be between 1 and 50.",
  "instance": "/api/v1/restaurants",
  "code": "VALIDATION_ERROR"
}
```

The shape is shared by automatic model validation, unknown-query rejection, controller-level 404/409 responses, routing 404/405/415 responses, and unexpected 500 responses.

## Error catalogue

| Error code | HTTP status | Meaning / standard detail |
|---|---:|---|
| `VALIDATION_ERROR` | `400` | One or more request values are invalid. |
| `UNKNOWN_QUERY_PARAMETER` | `400` | The request contains a query parameter this endpoint does not support. |
| `RESTAURANT_NOT_FOUND` | `404` | The requested restaurant was not found. |
| `ORDER_NOT_FOUND` | `404` | The requested order was not found. |
| `ROUTE_NOT_FOUND` | `404` | The requested route or resource was not found. |
| `METHOD_NOT_ALLOWED` | `405` | This HTTP method is not supported for the requested route. |
| `ORDER_ALREADY_DELIVERED` | `409` | A delivered order cannot be cancelled. |
| `UNSUPPORTED_MEDIA_TYPE` | `415` | The request content type is not supported by this endpoint. |
| `INTERNAL_ERROR` | `500` | An unexpected error occurred. Please try again later. |

## Query parameter policy and pagination

Unknown query parameters are rejected with `400 UNKNOWN_QUERY_PARAMETER`; they are not silently ignored. This catches misspellings such as `?are=Bole` rather than pretending the filter was applied. `RestaurantQuery` supports `area`, repeated `areas`, `maxFeeEtb`, `page`, and `limit`. Menu pagination supports `page` and `limit`.

Both collection endpoints have defaults and a hard maximum `limit` of 50. `page` must be between 1 and 1,000,000 and `limit` must be between 1 and 50. The page ceiling also prevents integer overflow when calculating the in-memory paging offset. A collection can therefore never return an unbounded result. A valid query with no matches returns the same collection envelope with `items: []` and HTTP `200`.

## Swagger and HTTP tests

Swagger is available in Development. Every action declares its success and error response types with `ProducesResponseType`, including `ApiProblemDetails` for errors.

Update `@AddisEats.Api_HostAddress` in `AddisEats.Api.http` to the local address printed by `dotnet run`. Requests cover:

- paginated collection reads and filters;
- empty search results;
- route constraint failures;
- unknown query parameters;
- valid and invalid limits;
- order creation and its `Location` header;
- order status patch returning `204` with no body;
- conflict when attempting to cancel a delivered order.

## Run

```bash
dotnet restore
dotnet build
dotnet run
```

## Project structure

```text
AddisEats.Api/
├── Controllers/
├── DTOs/
│   ├── ApiProblemDetails.cs
│   ├── CollectionResponse.cs
│   ├── MenuQuery.cs (in RestaurantQuery.cs)
│   └── RestaurantQuery.cs
├── Filters/
│   └── RejectUnknownQueryParametersFilter.cs
├── Models/
├── Services/
├── AddisEats.Api.http
├── Program.cs
├── appsettings.json
└── AddisEats.Api.csproj
```
