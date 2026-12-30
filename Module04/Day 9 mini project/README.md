# Addis Eats API — Day 9 Mini Project

This mini project extends the Day 9 exercises and the Day 8 Addis Eats API. It contains three application middleware components (correlation ID, request timing, and API-key protection), the existing global exception middleware, one MVC audit action filter, and a documented request pipeline.

## Requirements checklist

- [x] `CorrelationIdMiddleware` accepts `X-Correlation-Id` or generates a GUID, assigns `HttpContext.TraceIdentifier`, and returns the ID in the response header.
- [x] `RequestTimingMiddleware` logs method, path, status, elapsed milliseconds, and correlation ID. It uses `Warning` when elapsed time is greater than 1000 ms.
- [x] `ApiKeyMiddleware` protects only the `/admin` branch and returns immediately with 401 if the key is missing or invalid.
- [x] `AuditActionFilter` logs the selected action and its bound arguments.
- [x] No scoped service is injected into any middleware constructor.
- [x] `ExceptionHandlingMiddleware` is the first middleware registered after `builder.Build()`.
- [x] Correlation IDs are included in timing logs, error response bodies (`traceId`), and the `X-Correlation-Id` response header.
- [x] The pipeline contains commented future positions for `UseRateLimiter`, `UseAuthentication`, and `UseAuthorization`.

## 1. Middleware components

### ExceptionHandlingMiddleware

This is the first middleware. It wraps every later middleware and endpoint in a `try/catch`. An unhandled exception is logged with the correlation identifier and returned as a generic `500 INTERNAL_ERROR` Problem Details response. The response includes `traceId`; internal exception details are not exposed to the client.

### CorrelationIdMiddleware

The middleware reads `X-Correlation-Id` from the request. If the value is absent or whitespace, it generates a GUID in `N` format. It then:

1. assigns the value to `HttpContext.TraceIdentifier`;
2. registers an `OnStarting` callback that writes `X-Correlation-Id` to the response;
3. calls the next middleware.

Because it runs before timing, the timing middleware can include the same ID in its log. Because it runs before status handling, routing, and endpoints, ordinary error responses also receive the response header. Error bodies created with `ApiProblem.Create` include the same ID as `traceId`.

### RequestTimingMiddleware

A `Stopwatch` measures the downstream pipeline. The `finally` block logs HTTP method, request path, response status code, elapsed milliseconds, and `HttpContext.TraceIdentifier`. Requests taking **more than 1000 ms** use `LogLevel.Warning`; other requests use `LogLevel.Information`.

Representative log format (the values below are illustrative, not captured runtime output):

```text
HTTP GET /api/v1/restaurants responded 200 in 12.34 ms. CorrelationId: demo-request-001
```

### ApiKeyMiddleware and the `/admin` Map branch

`app.Map("/admin", ...)` creates a separate branch. The branch runs its own routing, then `ApiKeyMiddleware`, then maps the `AdminController` dashboard action. The middleware checks `X-Api-Key` against `AdminApiKey` in `appsettings.json`.

If the header is missing or incorrect, it writes a `401 API_KEY_REQUIRED` error containing `traceId` and returns without calling `_next`. Consequently, `AdminController.Dashboard` is not executed. If the key is valid, `_next` runs and the controller logs `ADMIN CONTROLLER EXECUTED`.

The configured key is a local learning value only. Never use a committed sample key as a production secret.

## 2. Audit action filter

`Filters/AuditActionFilter.cs` implements `IAsyncActionFilter` and logs the MVC action's display name, bound action arguments, and correlation ID before calling the action delegate.

**Why not middleware?** Middleware runs before MVC has selected an action and bound its parameters, while an action filter receives the selected action and its bound arguments.

The filter is registered globally through `MvcOptions` and resolved as a scoped MVC filter service. This is not middleware constructor injection.

## 3. Fully ordered request pipeline

The order below is the order authored in `Program.cs`. The future middleware lines are deliberately present but commented out until their corresponding services and policies are configured.

| Order | Program.cs registration | Reason for position |
|---:|---|---|
| 1 | `UseMiddleware<ExceptionHandlingMiddleware>()` | First: catches unhandled failures from every middleware and endpoint after it. |
| 2 | `UseMiddleware<CorrelationIdMiddleware>()` | Establishes `TraceIdentifier` and response header before downstream work and logging. |
| 3 | `UseMiddleware<RequestTimingMiddleware>()` | Times all later pipeline work and can log the correlation ID. |
| 4 | `UseStatusCodePages(...)` | Converts otherwise-empty error status responses into the API's consistent Problem Details body. |
| 5 | `UseHttpsRedirection()` | Redirects HTTP requests before routing and endpoint execution. |
| 6 | `UseRouting()` | Selects the endpoint and makes its metadata available to later components. |
| 7 | `UseCors("FrontendPolicy")` | Applies the CORS policy after routing and before endpoint execution. |
| 8 | `UseRateLimiter()` — commented | Future rate limiting; endpoint-specific policies belong after routing. |
| 9 | `UseAuthentication()` — commented | Future authentication; establishes `HttpContext.User`. |
| 10 | `UseAuthorization()` — commented | Future authorization; evaluates endpoint authorization metadata after authentication. |
| 11 | `Map("/admin", ...)` | Creates the isolated admin branch; API-key validation runs before its controller endpoint. |
| 12 | `MapControllers()` | Maps the existing attribute-routed restaurant/order API controllers. |

`AdminController` is conventionally routed inside the `/admin` branch only. The branch's own `UseRouting` and `UseEndpoints` allow the API-key middleware to execute before the dashboard action. The normal API controllers remain mapped by the main `MapControllers()` call.

## 4. Verify the correlation ID and error responses

Open `AddisEats.Api.http` with the REST Client extension or use curl. Update the host address to the HTTPS URL printed by `dotnet run`.

1. Send the request containing `X-Correlation-Id: mini-project-check-001`. Confirm the response header contains exactly that value.
2. Send the same request without the header. Confirm the server returns a generated `X-Correlation-Id` value.
3. Request a missing route. Confirm the error body has a `traceId` and the response header has the same correlation ID.
4. Call the deliberate exception endpoint in Development. Confirm the 500 body has a `traceId`, the response header matches, and the server log includes the ID.
5. Find the corresponding request timing log. Confirm the same ID appears in its `CorrelationId` field.

## 5. Prove the API-key middleware short-circuits the controller

Run these two requests:

```http
GET https://localhost:7001/admin/dashboard
```

Expected: `401 Unauthorized`, an `API_KEY_REQUIRED` response with `traceId`, and **no** `ADMIN CONTROLLER EXECUTED` log line.

Then send:

```http
GET https://localhost:7001/admin/dashboard
X-Api-Key: day9-admin-key-for-local-learning-only
```

Expected: `200 OK` and an `ADMIN CONTROLLER EXECUTED` log line. This demonstrates that the controller only runs when the middleware calls `_next`.

## 6. Test the audit action filter

Call any MVC controller action, for example `GET /api/v1/restaurants`. Find the `AUDIT action ...; bound arguments: ...; CorrelationId: ...` log entry. For a route with parameters or a request DTO, the bound argument values should be visible in the audit line.

## 7. Build and run

```bash
dotnet restore
dotnet build
dotnet run
```

The project targets .NET 8. Swagger and the deliberate exception test endpoint are available only in Development.

## 8. Important implementation note

The project keeps the existing Day 8 restaurant/order API, DTO validation, service result pattern, and standard error response model. The sample API key is for local demonstration only. The three new middleware constructors depend only on `RequestDelegate`, `ILogger<T>`, or application-wide `IConfiguration`; no scoped service is captured by a middleware instance.
