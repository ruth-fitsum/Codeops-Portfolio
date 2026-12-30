# Addis Eats API — Day 10 Exercises

This project continues the Day 9 mini project. It focuses on structured logging, correlation context, safe log content, response metadata, XML documentation, Swagger grouping, and an OpenAPI/Postman workflow.

## Day 10 checklist

- [x] Service log calls use message templates with named placeholders; no string concatenation or interpolated strings are used in logger calls.
- [x] `appsettings.json` sets `AddisEats.Api` to `Debug`, and `Microsoft` plus `Microsoft.EntityFrameworkCore` to `Warning`.
- [x] `OrderService` includes the current correlation ID in its log entries.
- [x] Audit logging records action and argument metadata, not submitted values that may identify a person or act as credentials.
- [x] Order actions document their successful and error status codes with response types.
- [x] XML documentation generation is enabled and warning 1591 is suppressed; order endpoints have summaries, parameters, and response tags.
- [x] Controllers are tagged and Swagger has an API title and description.
- [x] `docs/openapi.json` is included as the OpenAPI snapshot; a Postman collection is in `docs/postman/`.
- [ ] Runtime log-volume comparison, one-hour log privacy review, Swagger screenshot, and Postman failure observations must be completed against your locally running API. They are not fabricated in this package.

## 1. Structured logging

A message template separates the stable event message from its values. For example:

```csharp
_logger.LogInformation(
    "Created order {OrderId} for restaurant {RestaurantId} with {ItemCount} item lines. CorrelationId: {CorrelationId}",
    order.Id, restaurant.Id, lines.Count, CorrelationId);
```

Do not use `$"..."`, `+`, or preformatted strings as the first argument to a logger method. Named placeholders let logging providers store values as structured fields, filter them, and query them independently.

## 2. Logging levels and volume comparison

`appsettings.json` contains:

```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "AddisEats.Api": "Debug",
    "Microsoft": "Warning",
    "Microsoft.EntityFrameworkCore": "Warning"
  }
}
```

To record the volume difference for one equivalent request:

1. Temporarily set `AddisEats.Api` to `Information`; restart the app.
2. Send exactly one request, for example `GET /api/v1/orders/1`, and count the emitted lines for that request (record application and framework lines separately).
3. Change only `AddisEats.Api` to `Debug`; restart and repeat the identical request.
4. Record counts and the difference below. Do not compare requests with different routes or request IDs.

| Setting | Application log lines | Framework log lines | Total |
|---|---:|---:|---:|
| `AddisEats.Api = Information` | _____ | _____ | _____ |
| `AddisEats.Api = Debug` | _____ | _____ | _____ |
| Difference | _____ | _____ | _____ |

Expected explanation: Debug enables additional application diagnostic events. Microsoft framework categories remain at Warning, so their lower-severity events should remain filtered. Actual counts depend on runtime, hosting, and provider configuration; fill them from your console output.

## 3. How OrderService receives the correlation ID

`Program.cs` registers `AddHttpContextAccessor()`. `OrderService` receives the singleton `IHttpContextAccessor` and reads `HttpContext.TraceIdentifier` for the active request when writing a log. The correlation middleware sets that identifier earlier in the pipeline, so the service can include the same ID without receiving `HttpContext` as a method argument.

Example expected shape (illustrative, not captured runtime output):

```text
info: AddisEats.Api.Services.OrderService[0]
      Retrieved order 1. CorrelationId: 59f0... 
```

## 4. One-hour log privacy review

### Risk found in the Day 9 audit log

The Day 9 filter serialized bound argument values into a log message. A `CreateOrderRequest` can contain customer name, mobile number, delivery area, and delivery instructions. Those values should not be copied into routine logs. Depending on the endpoint and arguments, other sensitive values include passwords, API keys, bearer tokens, session cookies, email addresses, home/delivery addresses, payment details, and free-text notes.

### Fix applied

The audit filter now records the action name and argument names/types only. It never writes bound argument values. Service logs use order IDs, restaurant IDs, item counts, statuses, and correlation IDs; they do not log customer names, mobile numbers, delivery instructions, API keys, or request bodies. Do not log authorization headers, cookies, or raw exception messages from untrusted input.

### Record your one-hour review

Run the application for an hour using representative requests. Search the logs for names, phone-number patterns, email addresses, tokens, cookies, API keys, addresses, payment data, and request-body fragments. Record findings without pasting actual sensitive values here:

| Potential identifier/credential | Found? | Location/category | Fix or confirmation |
|---|---|---|---|
| Customer name/mobile | _____ | _____ | Audit filter now omits values; verify other providers |
| Delivery instructions/address | _____ | _____ | Do not log request body/free text |
| API key / Authorization / Cookie | _____ | _____ | Never log secret headers or credentials |
| Email / payment information | _____ | _____ | Omit or irreversibly mask if business need exists |
| Correlation ID | _____ | _____ | Keep only for request tracing; restrict retention/access |

A correlation ID is a trace key, not an authentication credential. Still treat logs as operational data and restrict access/retention because IDs link events from the same request.

## 5. Order response metadata

`OrdersController` now documents:

- `GET /api/v1/orders/{id}`: 200 `OrderDto`, 404 `ApiProblemDetails`.
- `POST /api/v1/orders`: 201 `OrderDto`, 400 `ApiProblemDetails`, 404 `ApiProblemDetails`.
- `PATCH /api/v1/orders/{id}`: 204 (no body), 400/404/409 `ApiProblemDetails`.

`RestaurantsController` retains response metadata for its 200/400/404 responses. The admin dashboard is tagged separately; its API-key 401 is produced by branch middleware rather than the controller action.

## 6. XML documentation and examples

The project file enables `GenerateDocumentationFile` and adds `1591` to `NoWarn`. XML comments on order endpoints describe the operation, parameters, and response codes. `CreateOrderRequest` includes an example JSON document and example values on its properties. Swagger reads the generated XML file from the application output directory.

## 7. Swagger tags and screenshot

Controller tags are `Restaurants`, `Orders`, and `Admin`. Swagger's OpenAPI header is:

- Title: **Addis Eats API**
- Description: **Restaurant discovery, menu browsing, and order management API.**

Run in Development, open `/swagger`, and capture the page showing the Restaurants, Orders, and Admin groups. Save the screenshot as `docs/swagger-grouped.png` before submission. This screenshot is intentionally not fabricated; it must come from your running Swagger UI.

## 8. OpenAPI export and Postman import

`docs/openapi.json` is the committed OpenAPI 3.0.1 snapshot for the public restaurant and order endpoints. `docs/postman/AddisEats-Day10.postman_collection.json` is an importable collection for the same endpoints.

For the assignment's live export/import check:

1. Start the API in Development and open `/swagger`.
2. Open `/swagger/v1/swagger.json` in the browser and save it as `docs/openapi.json` (replace the maintained snapshot with the generated output).
3. In Postman choose **Import → File**, select `docs/openapi.json`, then import the collection JSON if desired.
4. Set the `baseUrl` variable to the HTTPS URL printed by `dotnet run`.
5. Run the requests and record any failures below. A self-signed local HTTPS certificate may need to be trusted, or SSL certificate verification temporarily disabled in Postman for local testing only.

| Endpoint | Result | Failure and reason (if any) |
|---|---|---|
| `GET /api/v1/restaurants` | _____ | _____ |
| `GET /api/v1/restaurants/{id}` | _____ | _____ |
| `GET /api/v1/restaurants/{id}/menus` | _____ | _____ |
| `GET /api/v1/orders/{id}` | _____ | _____ |
| `POST /api/v1/orders` | _____ | _____ |
| `PATCH /api/v1/orders/{id}` | _____ | _____ |

The included JSON snapshot is hand-maintained because this environment cannot execute the .NET SDK to generate Swagger output. Replace it with the live generated document before treating it as the authoritative export. Do not claim an endpoint failed until you have run it and recorded the actual response.

## Build and run

```bash
dotnet restore
dotnet build
dotnet run
```

The project targets .NET 8. The execution environment used to prepare this archive did not have `dotnet` installed, so compilation and live Swagger/Postman checks remain to be completed locally.
