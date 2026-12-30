# Addis Eats API — Day 9 Exercises

This project continues the Day 8 Mini Project and adds correlation IDs, request timing, an `/admin` API-key branch, a scoped-service lifetime experiment, a protected diagnostic endpoint, and an MVC action audit filter. The existing restaurant/order API and Day 8 validation/error handling remain in place.

## 1. CorrelationIdMiddleware

`Middleware/CorrelationIdMiddleware.cs` reads `X-Correlation-Id`. If the request does not contain a non-empty value, it creates a GUID in `N` format. It assigns the value to `HttpContext.TraceIdentifier` and adds the same value to the response header. It runs before request timing so downstream logs and the response share one identifier.

Try:

```http
GET https://localhost:7000/api/v1/restaurants
X-Correlation-Id: day9-test-001
```

Use the actual HTTPS address printed by `dotnet run`. Confirm the response includes `X-Correlation-Id: day9-test-001`. Repeat without the request header; the server generates an ID.

## 2. RequestTimingMiddleware

`Middleware/RequestTimingMiddleware.cs` starts a `Stopwatch`, awaits the rest of the pipeline, and logs method, path, response status, elapsed milliseconds, and `HttpContext.TraceIdentifier` in a `finally` block. Requests taking **more than 1000 ms** are logged at `Warning`; all others are logged at `Information`. The correlation middleware is registered before it, so the ID is already available to the timing log.

A representative log template is:

```text
HTTP GET /api/v1/restaurants responded 200 in 12.34 ms. CorrelationId: day9-test-001
```

The numeric duration and status are examples, not captured output from your machine.

## 3. Final middleware and endpoint order

The relevant `Program.cs` pipeline is documented here in execution order:

| Order | Registration | Why it is here |
|---:|---|---|
| 1 | `CorrelationIdMiddleware` | Establishes the request ID before downstream middleware and endpoint logs. |
| 2 | `RequestTimingMiddleware` | Measures the downstream pipeline and logs the ID established in step 1. |
| 3 | `ExceptionHandlingMiddleware` | Catches unhandled errors from status handling and endpoints, returning the API's standard 500 response. It is inside timing so timing sees the final 500 status. |
| 4 | `UseStatusCodePages` | Converts otherwise-empty 404/405/415 responses into the API's standard error format. |
| 5 | Development Swagger and test endpoint | Exposes API documentation and a deliberate exception route only in Development. |
| 6 | `UseHttpsRedirection` | Redirects HTTP requests to HTTPS before application endpoints run. |
| 7 | `UseCors` | Applies the configured frontend policy before authentication/authorization and endpoint execution. |
| 8 | `UseAuthentication` | Builds `HttpContext.User` from the incoming credentials. Must precede authorization. |
| 9 | `UseAuthorization` | Evaluates endpoint authorization metadata using the authenticated user. |
| 10 | `Map("/admin", ...)` | Creates a separate `/admin` branch; the API-key middleware affects only this branch. |
| 11 | `RequestScopeProbeMiddleware` | Resolves its scoped dependency through `InvokeAsync` for each request, after the main security middleware. |
| 12 | Diagnostic route and `MapControllers` | Maps the scope demonstration and MVC endpoints after the middleware they depend on. |

The `/admin` branch is intentionally separate: requests to `/admin` require `X-Api-Key`, while ordinary restaurant/order routes do not.

## 4. ApiKeyMiddleware and Map branch

`ApiKeyMiddleware` checks the `X-Api-Key` request header against `AdminApiKey` in `appsettings.json`. A missing or incorrect key returns `401 Unauthorized` immediately and does not call the next branch delegate. `app.Map("/admin", ...)` creates a branch, so the check is limited to `/admin`.

For this local exercise only, the sample key is `day9-admin-key-for-local-learning-only`. Do not commit real API keys or use this demonstration configuration in production.

```bash
curl -i https://localhost:7000/admin
curl -i -H "X-Api-Key: day9-admin-key-for-local-learning-only" https://localhost:7000/admin
```

Expected behavior: first request is 401; second request reaches the branch endpoint and returns 200. Adjust the port and certificate handling for your local setup.

## 5. Scoped service: constructor vs InvokeAsync

`RequestScopeProbe` is registered as scoped and creates a new `Guid` for each request.

### Incorrect constructor experiment

`Middleware/ConstructorInjectionExperimentMiddleware.cs` intentionally demonstrates the wrong pattern. Convention-based middleware is constructed as part of the application pipeline and is not constructed once per request. A scoped service must not be captured by that middleware constructor.

To reproduce in a scratch branch only:

1. Temporarily replace `app.UseMiddleware<RequestScopeProbeMiddleware>();` with `app.UseMiddleware<ConstructorInjectionExperimentMiddleware>();`.
2. Build and run. With scope validation enabled, expect a lifetime validation exception indicating that a scoped service cannot be resolved from the root provider (the exact wording depends on host/runtime settings).
3. Restore the correct middleware registration. Do not leave the incorrect experiment in the submitted final pipeline.

### Correct InvokeAsync experiment

The final `RequestScopeProbeMiddleware` injects `RequestScopeProbe` as an `InvokeAsync` parameter. ASP.NET Core resolves it from the current request scope. The `/api/v1/diagnostics/scope` endpoint returns the same scoped instance ID that the middleware logs for that request.

Run two requests from separate terminals as close together as possible:

```bash
curl -k https://localhost:7000/api/v1/diagnostics/scope
curl -k https://localhost:7000/api/v1/diagnostics/scope
```

Each request should have its own scope ID. For each individual request, the ID in the endpoint response should match the ID in that request's `Scope probe` middleware log. Concurrent requests do not share the scoped service instance. Record your actual output below; do not copy the example placeholders as observed results.

**My runtime observation:**

- Constructor injection experiment (exact exception text): `RECORD AFTER RUNNING`
- InvokeAsync experiment (IDs/logs from two requests): `RECORD AFTER RUNNING`

## 6. Authentication before authorization

A small demo Bearer authentication handler is included only to make the ordering exercise testable. The protected route is `GET /api/v1/diagnostics/protected`. Use this local token: `day9-demo-token`.

Correct order in the final `Program.cs`:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

Test the protected route:

```bash
curl -i https://localhost:7000/api/v1/diagnostics/protected
curl -i -H "Authorization: Bearer day9-demo-token" https://localhost:7000/api/v1/diagnostics/protected
```

The unauthenticated request should be challenged (401); the valid token should reach the action (200).

### Scratch-branch reversed-order experiment

In a separate scratch branch, swap the two registrations so `UseAuthorization()` comes before `UseAuthentication()`. Restart the application and call the protected endpoint with and without the demo token. Record the exact response body/status and server log output from your run below. ASP.NET Core can emit a diagnostic warning that authorization ran before authentication; exact wording and observable behavior depend on the framework version and hosting configuration. Do not present a predicted message as a captured log.

**My reversed-order runtime observation (exact response and log):** `RECORD AFTER RUNNING`

Restore authentication-before-authorization after the experiment.

## 7. AuditActionFilter

`Filters/AuditActionFilter.cs` logs the MVC action display name, bound action arguments, and correlation ID before the action executes. It is registered globally through MVC options as a service filter.

**Why not middleware?** Middleware runs before MVC model binding and does not receive the action's bound argument dictionary or action metadata in the same direct way.

Note: avoid logging secrets or sensitive personal data in production audit logs; this exercise logs the bound values to demonstrate the filter lifecycle.

## 8. Run and verify

```bash
dotnet restore
dotnet build
dotnet run
```

Use the HTTPS URL printed by the application. If the local development certificate is not trusted, use `curl -k` for local-only testing. Open `AddisEats.Api.http` in VS Code with the REST Client extension or Visual Studio and update its host address.

### Day 9 verification checklist

- [ ] Supplied correlation ID is returned unchanged in the response header.
- [ ] Missing correlation ID is generated and returned.
- [ ] Timing log contains method, path, status, elapsed milliseconds, and correlation ID.
- [ ] A request over 1000 ms is logged at Warning (test with a temporary delay if needed).
- [ ] `/admin` without a key returns 401; correct key reaches the branch.
- [ ] Admin key middleware does not affect `/api/v1/restaurants`.
- [ ] Constructor-injection failure is reproduced and recorded in a scratch branch.
- [ ] InvokeAsync experiment is run from two terminals and actual IDs are recorded.
- [ ] Reversed authentication/authorization order is tested and exact output is recorded.
- [ ] Audit filter logs action name and bound arguments.
- [ ] Final pipeline order is restored and explained above.

## Existing Day 8 behavior

The Day 8 validation DTOs, custom Ethiopian mobile/ETB validators, `Result<T>` business outcomes, server-calculated order totals, and global exception response format remain part of this project. See the existing source folders and `AddisEats.Api.http` for those exercises.

## Project structure additions

```text
AddisEats.Api/
├── Authentication/
│   └── DemoHeaderAuthenticationHandler.cs
├── Controllers/
│   └── DiagnosticsController.cs
├── Filters/
│   └── AuditActionFilter.cs
├── Middleware/
│   ├── ApiKeyMiddleware.cs
│   ├── CorrelationIdMiddleware.cs
│   ├── ConstructorInjectionExperimentMiddleware.cs
│   ├── RequestScopeProbeMiddleware.cs
│   └── RequestTimingMiddleware.cs
├── Services/
│   └── RequestScopeProbe.cs
└── Program.cs
```
