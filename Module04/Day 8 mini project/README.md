# Addis Eats API — Day 8 Mini Project

## Goal

Day 8 applies consistent validation, explicit business results, and global exception handling across the entire API. It builds on the Day 7 resource-oriented API. This is a complete project, not just the order-creation endpoint.

## Design guarantees

1. Every request DTO validates its own fields with explicit messages. ASP.NET Core reports all invalid fields in one `400 VALIDATION_ERROR` response.
2. `EthiopianMobileAttribute` accepts local `09`/`07` and international `+251`/`00251` forms.
3. `EtbAmountAttribute` validates the server-calculated `Order.TotalEtb`; it is run explicitly before the order is stored. It is deliberately not on a request DTO because no client-supplied monetary amount is accepted.
4. `CreateOrderRequest : IValidatableObject` requires delivery instructions when `DeliveryArea` is `Other`.
5. No request type contains a total, price, delivery fee, or other monetary input. The server calculates order totals from menu prices and the restaurant's delivery fee. JSON unknown-member handling rejects an attempted `totalEtb` property.
6. Every service method that can fail returns `Result<T>`. Expected business failures are values (`Error`), not exceptions.
7. `ExceptionHandlingMiddleware` is the first middleware registered after `Build()`. It logs the exception with `HttpContext.TraceIdentifier` and returns a generic 500 ProblemDetails response.
8. Every error response has the same shape: `type`, `title`, `status`, `detail`, `instance`, `code`, `traceId`, and `errors`. No response contains an exception message or stack trace.
9. `limit` remains capped at 50. Collections remain paginated.

## Validation layers

| Layer | Responsibility | Example |
|---|---|---|
| Request DTO annotations | Required, ranges, lengths, enum and collection constraints | Customer name, restaurant ID, item quantity |
| Custom attributes | Reusable domain formats | Ethiopian mobile number |
| Cross-property validation | Rules requiring multiple properties | `Other` delivery area requires instructions |
| Service `Result<T>` | Expected business failures | Missing menu item, empty order, invalid business quantity |
| Global exception middleware | Unexpected faults only | Deliberate test exception |

### Ethiopian mobile formats

Accepted: `0912345678`, `0712345678`, `+251912345678`, `+251712345678`, `00251912345678`, `00251712345678`.

Rejected: `091234567`, `0812345678`, `+251812345678`, `0025191234567`.

### ETB amount attribute

`EtbAmountAttribute` rejects zero, negatives and values with more than two decimal places. `480.505` fails; `480.50` succeeds. It is applied to the server-side `Order.TotalEtb` property, then explicitly executed after the server calculates the amount. It is not exposed as client input.

## Routes

| Method | Path | Purpose | Success | Failure |
|---|---|---|---:|---|
| GET | `/api/v1/restaurants` | Search/paginate restaurants (`area`, repeated `areas`, `page`, `limit`) | 200 | 400 validation/unknown query; 405; 500 unexpected |
| GET | `/api/v1/restaurants/{id:int}` | Restaurant detail | 200 | 404; 400 unknown query; 405; 500 unexpected |
| GET | `/api/v1/restaurants/{id:int}/menus` | Paginated menu | 200 | 400 validation/unknown query; 404; 405; 500 unexpected |
| GET | `/api/v1/orders/{id:int}` | Order detail | 200 | 404; 400 unknown query; 405; 500 unexpected |
| POST | `/api/v1/orders` | Create order; server calculates total | 201 + Location | 400 validation/business; 404 restaurant/menu item; 405; 415; 500 unexpected |
| PATCH | `/api/v1/orders/{id:int}` | Update order status | 204 | 400 validation; 404; 405; 409; 415; 500 unexpected |

No path accepts monetary values. Restaurant filtering intentionally does not accept `maxFeeEtb`; a money value supplied by the caller is not part of this API's request contract.

## Result and business error catalogue

Every method on `IRestaurantService` and `IOrderService` returns `Result<T>`. The controller maps `Error.Code` to HTTP status; services do not return HTTP results or throw for expected business conditions.

| Code | HTTP | Real request that produces it |
|---|---:|---|
| `VALIDATION_ERROR` | 400 | POST with missing/invalid request fields, invalid mobile, or `totalEtb` as an unknown JSON member |
| `UNKNOWN_QUERY_PARAMETER` | 400 | `GET /api/v1/restaurants?are=Bole` |
| `RESTAURANT_NOT_FOUND` | 404 | POST an order with `restaurantId: 9999`, or GET a missing restaurant |
| `ORDER_NOT_FOUND` | 404 | GET `/api/v1/orders/9999` |
| `ROUTE_NOT_FOUND` | 404 | GET `/api/v1/not-a-real-resource` |
| `METHOD_NOT_ALLOWED` | 405 | DELETE `/api/v1/orders/1` |
| `ORDER_ALREADY_DELIVERED` | 409 | Mark order 1 delivered, then PATCH it to Cancelled |
| `UNSUPPORTED_MEDIA_TYPE` | 415 | POST to `/api/v1/orders` with `Content-Type: text/plain` |
| `INTERNAL_ERROR` | 500 | Development-only deliberate exception route |
| `INVALID_QUANTITY` | 400 | POST an order line with quantity `51` (request validation permits a non-negative integer; service enforces the business maximum of 50) |
| `MENU_ITEM_NOT_FOUND` | 404 | POST an order with a menu item ID not belonging to the selected restaurant |
| `ORDER_ITEMS_REQUIRED` | 400 | POST an order with `items: []` |

All twelve catalogue codes have a corresponding request in `AddisEats.Api.http`. `ORDER_ITEMS_REQUIRED` is deliberately checked by the service rather than a DTO `[MinLength]` rule so the business result can be exercised through HTTP. `[MinLength]` is applied to optional delivery instructions (when present, they cannot be an empty string).

## Standard error shape

Every error response, including automatic model validation, unknown query parameters, routing errors, service business failures and unexpected exceptions, uses this shape:

```json
{
  "type": "about:blank",
  "title": "Request validation failed",
  "status": 400,
  "detail": "Request validation failed for 2 field(s).",
  "instance": "/api/v1/orders",
  "code": "VALIDATION_ERROR",
  "traceId": "0H...",
  "errors": {
    "customerName": ["Customer name is required."],
    "customerMobile": ["Customer mobile number is required."]
  }
}
```

`errors` is always present (empty object for non-field errors). `traceId` is always present. The exception middleware logs the exception details server-side, but only the generic detail is returned to the caller. No stack trace or exception message is serialized.

## Middleware order

`app.UseMiddleware<ExceptionHandlingMiddleware>()` is the first middleware after `builder.Build()`. It wraps status-code handling, HTTPS redirection, CORS, authorization and every mapped controller endpoint. The `UseStatusCodePages` handler converts empty 404/405/415 responses into the same `ApiProblemDetails` structure.

The Development-only `GET /api/v1/test-errors/throw` route intentionally throws to verify that the middleware returns `500 INTERNAL_ERROR` with a trace ID and no stack trace. It is not mapped outside Development.

## HTTP tests

Open `AddisEats.Api.http` in VS Code with the REST Client extension or in Visual Studio. Update `@AddisEats.Api_HostAddress` to the address printed by `dotnet run`. Execute each request. The tests include:

- valid and invalid Ethiopian mobile numbers;
- invalid values across several fields in one request (confirm all appear under `errors`);
- `totalEtb` injection (must be rejected, never accepted or used);
- empty items, quantity 51 and unknown menu item business results;
- missing restaurant and missing order;
- unknown query parameter, unknown route, unsupported method and media type;
- delivered-order conflict;
- deliberate exception and trace ID.

The `.http` file includes a request for each catalogue code. Runtime response bodies and trace IDs are generated by your local server; do not treat documentation examples as captured test output.

## Run

```bash
dotnet restore
dotnet build
dotnet run
```

Swagger is enabled in Development. The project targets .NET 8.

## Project layout

```text
AddisEats.Api/
├── Attributes/       # EthiopianMobileAttribute, EtbAmountAttribute
├── Controllers/      # RestaurantsController, OrdersController
├── DTOs/             # Request/response DTOs, Result<T>, ProblemDetails
├── Filters/          # Reject unknown query parameters
├── Middleware/       # Global exception handler
├── Models/           # Restaurant, MenuItem, Order
├── Services/         # Result-returning service contracts and implementations
├── Program.cs
├── AddisEats.Api.http
└── README.md
```
