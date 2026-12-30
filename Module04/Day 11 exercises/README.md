# Addis Eats API — Day 10 Mini Project

A continuation of the Day 9 mini project. This version makes logging consistent and privacy-safe, and supplies the API documentation artifacts required for the Day 10 mini project.

## 1. What is included

- Three custom middleware components retained from Day 9: exception handling, correlation ID, and request timing.
- One API-key middleware isolated to the `/admin` branch.
- One global audit action filter that records safe argument summaries only.
- Structured logging templates across all application log calls.
- Category-specific logging levels and console scopes.
- `ProducesResponseType` metadata for each controller action, including global 500 responses.
- XML documentation generation and Swagger summaries/response tags.
- A schema filter that adds examples to every DTO property represented in Swagger.
- Controller tags and `OpenApiInfo` title/description.
- Six documentation artifacts described in `docs/api-contract.md`.

## 2. Run the API

Requires the .NET 8 SDK.

```bash
dotnet restore
dotnet build
dotnet run --urls http://localhost:5080
```

Open Swagger at `http://localhost:5080/swagger` in Development. The generated OpenAPI document is at `http://localhost:5080/swagger/v1/swagger.json`.

The project cannot claim a successful local build or Postman run until these commands are executed on a machine with the .NET SDK.

## 3. Logging policy

The full policy is in [`docs/logging-policy.md`](docs/logging-policy.md). Its essential rules are:

1. Every `ILogger` call uses a stable message template and named placeholders.
2. Never log a phone number, name, email, address, delivery instruction, credential, API key, token, request body, or raw URL path/query.
3. Log only operational identifiers, counts, statuses, route templates, elapsed time, and exception type.
4. Every request-scoped application log line must carry the correlation ID in its scope or as an explicit property.
5. Review at least one hour of representative runtime logs before release.

### Category levels

`appsettings.json` configures:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "AddisEats.Api": "Debug",
      "Microsoft": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    },
    "Console": { "IncludeScopes": true }
  }
}
```

The application namespace receives Debug diagnostics. Framework and EF Core categories are limited to Warning and above. Console scopes are enabled so the correlation ID flows into service and filter log entries.

### Correlation ID flow

`CorrelationIdMiddleware` accepts only a bounded safe ID (`[A-Za-z0-9._-]`, up to 64 characters), otherwise generates a GUID. It sets `HttpContext.TraceIdentifier`, writes `X-Correlation-Id` on the response, and opens a logging scope. That ambient scope flows through the request's asynchronous execution context into `OrderService` and other downstream components. The timing and exception middleware also include the ID explicitly.

### Privacy-safe logging decisions

- `RequestTimingMiddleware` logs the route template, not `Request.Path` or query strings.
- `ExceptionHandlingMiddleware` logs the exception type, not the exception object or message.
- `AuditActionFilter` redacts sensitive argument names, writes string lengths, and omits complex DTO values instead of serializing them.
- `OrderService` and `RestaurantService` log IDs, statuses, counts, and outcomes only.
- `ApiKeyMiddleware` never logs the supplied key.

## 4. API response documentation

Every action documents its success and error status codes with the correct response body type. The global exception middleware can produce a 500 `ApiProblemDetails`, so 500 is documented on each action. The API-key branch's 401 is documented on the admin action even though the middleware short-circuits before the action executes.

See [`docs/api-contract.md`](docs/api-contract.md) for the complete endpoint/status/body matrix.

## 5. DTO examples and XML documentation

The project file enables XML documentation generation and suppresses only warning 1591. XML summaries and response tags are included on controller actions. `DtoExamplesSchemaFilter` adds property-level examples for the DTO schemas, including Addis Ababa examples such as Bole, Kazanchis, Shiro, ETB amounts, and a synthetic Ethiopian mobile number. The Create Order request also has a full schema example.

The examples are artificial training data. Do not replace them with real customer details.

## 6. Documentation artifacts

The six artifacts are listed in [`docs/api-contract.md`](docs/api-contract.md):

1. This `README.md`.
2. `docs/logging-policy.md`.
3. Generated XML documentation (`AddisEats.Api.xml`) created during build and consumed by Swagger.
4. `docs/api-contract.md`.
5. `docs/openapi.json`.
6. `docs/postman/AddisEats-Day10-MiniProject.postman_collection.json` and the companion execution record `docs/postman-validation.md`.

## 7. Import into Postman

Import `docs/openapi.json` directly into Postman. It is OpenAPI 3.0.1 and includes `http://localhost:5080` as its local server. No manual edits to the OpenAPI file are required. You can alternatively import the curated Postman collection.

The collection uses `{{adminApiKey}}` for the admin request. It is a local placeholder, not a production credential. Configure the API's `AdminApiKey` setting through an environment variable, then set the same local value in Postman's collection variables. For example, PowerShell: `$env:AdminApiKey = "local-dev-only-value"`; Bash: `export AdminApiKey="local-dev-only-value"`. Do not commit real keys.

## 8. Export a fresh OpenAPI document

After starting the API, run one of the scripts from the project root:

```bash
./scripts/export-openapi.sh http://localhost:5080
```

PowerShell:

```powershell
./scripts/export-openapi.ps1 -BaseUrl http://localhost:5080
```

The scripts save the live Swagger JSON to `docs/openapi.json`. Review the diff and commit the updated file. The included JSON is a source-reviewed contract snapshot; runtime-generated output should replace it after local verification.

## 9. Final verification checklist

- [ ] `dotnet build` succeeds.
- [ ] All application log calls use message templates.
- [ ] The same correlation ID appears in the response header, `OrderService` log scope, and timing log.
- [ ] No log line contains a phone number, name, address, token, API key, request body, or exception message.
- [ ] At least one hour of logs has been reviewed and findings recorded in `docs/postman-validation.md`.
- [ ] Swagger groups all controllers and shows all documented response codes with the correct schemas.
- [ ] Every DTO property has a useful example.
- [ ] `docs/openapi.json` is exported from the running API and committed.
- [ ] OpenAPI imports into Postman without editing the file.
- [ ] All Postman requests are executed; actual failures and causes are recorded.
- [ ] Capture the live grouped Swagger page to `docs/swagger-grouped.png` if your instructor requires a screenshot.
