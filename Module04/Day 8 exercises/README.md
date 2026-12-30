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
| `INVALID_QUANTITY` | `400` | Each item quantity must be between 1 and 50. |
| `MENU_ITEM_NOT_FOUND` | `404` | The requested menu item was not found at the selected restaurant. |
| `ORDER_ITEMS_REQUIRED` | `400` | An order must contain at least one menu item. |
| `INVALID_ORDER_TOTAL` | `400` | The calculated order total must be greater than zero. |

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

# Day 8 — Validation, Results, and exception handling

## 1. CreateOrderRequest validation

`CreateOrderRequest` now uses explicit validation messages:

| Attribute | Property | Rule | Example failure |
|---|---|---|---|
| `[Required]` | `CustomerName` | Must be supplied | Missing or null name |
| `[StringLength]` | `CustomerName` | 2–100 characters | `A` or a name over 100 characters |
| `[Required]` + `[Range]` | `RestaurantId` | Positive ID | `0` |
| `[Required]` + `[StringLength]` | `DeliveryArea` | 2–80 characters | Empty or overlong area |
| `[Required]` + `[MinLength]` | `Items` | At least one line | Empty array |
| `[Range]` | `OrderLineRequest.Quantity` | 1–50 | `0` or `51` |
| `[StringLength]` | `DeliveryInstructions` | Maximum 250 characters | 251 characters |

The API's automatic model-validation response is `400 VALIDATION_ERROR` in the shared ProblemDetails format.

## 2. Ethiopian mobile number validation

`Attributes/EthiopianMobileAttribute.cs` accepts the local prefixes `09` and `07`, and the international prefixes `+251` and `00251` followed by `9` or `7` and eight more digits.

| Number | Expected result | Reason |
|---|---|---|
| `0912345678` | Valid | Local 09 form |
| `0712345678` | Valid | Local 07 form |
| `+251912345678` | Valid | International +251 9 form |
| `00251712345678` | Valid | International 00251 7 form |
| `091234567` | Invalid | Too few digits |
| `0812345678` | Invalid | Unsupported local prefix |
| `+251812345678` | Invalid | Unsupported international subscriber prefix |
| `0025191234567` | Invalid | Too few digits |

These are expected validation outcomes from the regular expression. Run the eight POST examples or substitute each number in the valid order request to capture runtime results.

## 3. ETB amount validation

`Attributes/EtbAmountAttribute.cs` rejects values less than or equal to zero and any decimal value that changes when rounded to two places. `[Required]` handles a missing value separately.

| Value | Result | Explanation |
|---:|---|---|
| `480.505` | Rejected | Has three decimal places |
| `480.50` | Accepted | Positive and exactly two decimal places |
| `0` | Rejected | Zero is not a payable amount |
| `-12.50` | Rejected | Negative amount |

A small `EtbAmountValidationExample` DTO is included so the custom attribute can be tested independently from order totals.

## 4. Cross-property validation

`CreateOrderRequest` implements `IValidatableObject`: when `DeliveryArea` is `Other`, `DeliveryInstructions` must be supplied.

**Why not a property attribute?** A normal property attribute validates one property's value, while this rule needs to inspect two properties together.

## 5. Result<T> and Error

`DTOs/Result.cs` defines:

- `Error(Code, Message)` — a predictable business failure.
- `Result<T>` — either a success value or an error, exposed through `IsSuccess`.

`IOrderService.Place` now returns `Result<Order>`. It produces three distinct catalogue errors:

| Code | HTTP status | Trigger |
|---|---:|---|
| `INVALID_QUANTITY` | 400 | Quantity is outside 1–50 |
| `MENU_ITEM_NOT_FOUND` | 404 | Menu item does not belong to the selected restaurant |
| `ORDER_ITEMS_REQUIRED` | 400 | No order lines supplied to the service |

A successful result contains the newly created `Order`. The controller translates the result into HTTP status and the standard ProblemDetails response when it fails. The service does not know about HTTP responses.

## 6. Server-calculated order total

`totalEtb` has been removed from `CreateOrderRequest`. The request now contains menu item IDs and quantities. `OrderService` looks up the menu prices and calculates:

`total = sum(menu item price × quantity) + restaurant delivery fee`

For restaurant 1, menu item 15 is Injera at ETB 50 and the delivery fee is ETB 45. Ordering one Injera therefore produces a server-calculated total of **ETB 95.00**. A client cannot set the total to ETB 1. A request that still sends `totalEtb: 1` is rejected because unknown JSON members are disallowed; it does not create an order for ETB 1.

This prevents a client from changing the price by editing the request body. The server is the source of truth for menu prices and totals.

## 7. Exception middleware

`Middleware/ExceptionHandlingMiddleware.cs` is registered immediately after `builder.Build()`, before the other middleware. It:

1. Calls the next middleware in the pipeline.
2. Catches unexpected exceptions.
3. Logs the exception with the request trace ID.
4. Returns a generic `500 INTERNAL_ERROR` ProblemDetails response containing `traceId`.
5. Does not serialize the exception or stack trace to the client.

In Development only, `GET /api/v1/test-errors/throw` deliberately throws an exception to test the middleware. Do not expose this test route in production.

## 8. Error response capture — runtime verification required

The Day 7 README had **nine** catalogue codes, not eight. Day 8 adds three order-service business codes, so the full catalogue now has twelve. The following eight response examples cover eight distinct codes from that catalogue. They document the response contract; they are **not claimed to be captured runtime output**. Run the `.http` requests against the API and replace the example `instance` and `traceId` values with the actual response values before treating them as test evidence.

All examples share the same fields: `type`, `title`, `status`, `detail`, `instance`, and `code`. The deliberate exception additionally includes `traceId`.

### 400 — VALIDATION_ERROR

```json
{
  "type": "about:blank",
  "title": "Request validation failed",
  "status": 400,
  "detail": "Quantity must be between 1 and 50.",
  "instance": "/api/v1/orders",
  "code": "VALIDATION_ERROR"
}
```

### 400 — UNKNOWN_QUERY_PARAMETER

```json
{
  "type": "about:blank",
  "title": "Unknown query parameter",
  "status": 400,
  "detail": "Unsupported query parameter(s): are.",
  "instance": "/api/v1/restaurants",
  "code": "UNKNOWN_QUERY_PARAMETER"
}
```

### 404 — RESTAURANT_NOT_FOUND

```json
{
  "type": "about:blank",
  "title": "Restaurant not found",
  "status": 404,
  "detail": "The selected restaurant does not exist.",
  "instance": "/api/v1/orders",
  "code": "RESTAURANT_NOT_FOUND"
}
```

### 404 — ORDER_NOT_FOUND

```json
{
  "type": "about:blank",
  "title": "Order not found",
  "status": 404,
  "detail": "Order 9999 was not found.",
  "instance": "/api/v1/orders/9999",
  "code": "ORDER_NOT_FOUND"
}
```

### 405 — METHOD_NOT_ALLOWED

```json
{
  "type": "about:blank",
  "title": "Method not allowed",
  "status": 405,
  "detail": "This HTTP method is not supported for the requested route.",
  "instance": "/api/v1/orders/1",
  "code": "METHOD_NOT_ALLOWED"
}
```

### 409 — ORDER_ALREADY_DELIVERED

```json
{
  "type": "about:blank",
  "title": "Order state conflict",
  "status": 409,
  "detail": "A delivered order cannot be cancelled.",
  "instance": "/api/v1/orders/1",
  "code": "ORDER_ALREADY_DELIVERED"
}
```

### 415 — UNSUPPORTED_MEDIA_TYPE

```json
{
  "type": "about:blank",
  "title": "Unsupported media type",
  "status": 415,
  "detail": "The request content type is not supported by this endpoint.",
  "instance": "/api/v1/orders",
  "code": "UNSUPPORTED_MEDIA_TYPE"
}
```

### 500 — INTERNAL_ERROR

```json
{
  "type": "about:blank",
  "title": "Internal server error",
  "status": 500,
  "detail": "An unexpected error occurred. Please try again later.",
  "instance": "/api/v1/test-errors/throw",
  "code": "INTERNAL_ERROR",
  "traceId": "<actual trace identifier from the response>"
}
```

**Verification note:** the .NET SDK is not available in the environment where this ZIP was assembled, so the API could not be built or run here. The eight bodies above are contract examples based on the implementation, not captured responses. The `.http` file includes requests for runtime capture, including the Development-only deliberate exception route.

To verify the ETB attribute directly in a small C# test or debugger, run:

```csharp
using System.ComponentModel.DataAnnotations;
using AddisEats.Api.DTOs;

var invalid = new EtbAmountValidationExample { Amount = 480.505m };
var invalidResults = new List<ValidationResult>();
var invalidAccepted = Validator.TryValidateObject(invalid, new ValidationContext(invalid), invalidResults, validateAllProperties: true);
// invalidAccepted == false

var valid = new EtbAmountValidationExample { Amount = 480.50m };
var validResults = new List<ValidationResult>();
var validAccepted = Validator.TryValidateObject(valid, new ValidationContext(valid), validResults, validateAllProperties: true);
// validAccepted == true
```
