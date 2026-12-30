# Addis Eats API — Security Threat Model & Hardening Record (Day 13)

## 1. Six Threat-Model Questions (Answered Before Code Changes)

1. **Where can an untrusted client supply data or influence server state?**
   - Query strings on `GET /api/v1/restaurants` and `GET /api/v1/restaurants/{id}/menus` (`area`, `areas`, `page`, `limit`).
   - JSON request bodies on `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout`, `POST /api/v1/auth/change-password`, `POST /api/v1/orders`, `PATCH /api/v1/orders/{id}`, `POST /api/v1/restaurants/{id}/menus`, and `PUT /api/v1/restaurants/{id}/menus/{menuItemId}`.
   - HTTP headers (`Authorization` bearer token, `X-Correlation-Id`, `X-Api-Key`, `Origin`, and `Content-Length` / body stream).
   - **Already fine:** `JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow` rejects unexpected JSON fields, `OrderService.Place` binds `CustomerId` from the authenticated JWT `sub` claim and computes `TotalEtb` server-side from menu item prices plus delivery fee, and `RejectUnknownQueryParametersFilter` blocks unknown query parameters.

2. **How could a user escalate privileges, access another user's or restaurant's data, or bypass a policy?**
   - Self-registering privileged roles (`"role": "Restaurant"` or `"Courier"`) via `POST /api/v1/auth/register` if registration allows arbitrary role selection instead of defaulting/enforcing `Customer`.
   - Accessing or mutating another customer's, restaurant's, or courier's order by guessing or iterating `{id}` on `GET /api/v1/orders/{id}` or `PATCH /api/v1/orders/{id}`, or editing menus on another restaurant via `POST /api/v1/restaurants/{id}/menus` or `PUT /api/v1/restaurants/{id}/menus/{menuItemId}`.
   - **Already fine:** `OrdersController` and `RestaurantsController` enforce resource-based authorization handlers (`OrderReadOwnerHandler`, `OrderReadRestaurantHandler`, `OrderReadCourierHandler`, `OrderUpdateCustomerHandler`, `OrderUpdateRestaurantHandler`, `OrderUpdateCourierHandler`, `RestaurantOwnerHandler`), `VerifiedRestaurant` requires role `Restaurant` plus `verified=true`, and failed authorization returns `Forbid()` (`403`).

3. **Which endpoints or actions are abused by automated traffic, scraping, brute force, or oversized payloads?**
   - `POST /api/v1/auth/login`, `POST /api/v1/auth/register`, and `POST /api/v1/auth/refresh` are prime targets for credential stuffing and brute-force attacks.
   - `POST /api/v1/orders` and `GET /api/v1/orders` can be hammered with automated order spam or enumeration.
   - Large collection arrays or multi-megabyte request bodies (such as a 10 MB payload) could exhaust memory or request pipelines if unbounded.
   - **Already fine:** `AuthService` uses `PasswordHasher<User>` and rotates/revokes refresh tokens, and `OrderLineRequest.Quantity` is bounded (`1..50`). Rate limiting and a 2 MB request body limit were not yet configured.

4. **Where are secrets, keys, or sensitive fields stored, transmitted, or exposed?**
   - `Jwt:SigningKey` was previously present as a development string in `appsettings.json` and code fallback instead of stored exclusively in user secrets / environment configuration.
   - Sensitive request fields (`mobile`, `password`, `token`, `address`, `deliveryInstructions`) must never appear in logs or responses.
   - **Already fine:** `AuthService` omits `Password` and `PasswordHash` from `UserResponseDto` and excludes PII from JWT claims (`sub`, `jti`, `name`, `role`), while `AuditActionFilter` redacts sensitive arguments and `ExceptionHandlingMiddleware` returns generic `500` `ApiProblemDetails`.

5. **Which browser or cross-origin threats affect web clients calling this API?**
   - Cross-origin requests from unauthorized origins if CORS allows broad origins, and missing browser defensive headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Content-Security-Policy`) or leaking the `Server` header.
   - **Already fine:** `Program.cs` already defines `FrontendPolicy` reading `Frontend:AllowedOrigins` from configuration (and does not use `AllowAnyOrigin()`), though `app.UseCors("FrontendPolicy")` should be verified against the frontend origin (`http://localhost:5173` / `http://localhost:3000`) and security headers + `Server` header removal need to be added.

6. **What happens on malformed input, unexpected status codes, or downstream/middleware errors?**
   - Clients sending invalid JSON, oversized payloads, unknown fields, or exceeding rate limits must receive deterministic `application/problem+json` (`ApiProblemDetails`) responses without leaking stack traces or internal details.
   - **Already fine:** `ExceptionHandlingMiddleware`, `UseStatusCodePages`, and `ApiBehaviorOptions.InvalidModelStateResponseFactory` format errors consistently as `ApiProblemDetails` with `TraceId`.

---

## 2. Registration Role Escalation Test (`"role": "Restaurant"`)

- **Before Fix:** `RegisterRequest` exposed a public `Role` property (`UserRole? Role { get; set; }`), allowing `POST /api/v1/auth/register` with `"role": "Restaurant"` to register a `Restaurant` account directly (`201 Created` returning `"role": "Restaurant"`).
- **Fix:** Added a dedicated public self-registration request DTO (`PublicRegisterRequest` in `DTOs/AuthDtos.cs` with only `MobileNumber`, `Name`, and `Password`, while keeping `RegisterRequest` for internal/admin use) and updated `AuthService.Register` to assign `UserRole.Customer` unconditionally on public registration.
- **After Fix:** Sending `"role": "Restaurant"` to `POST /api/v1/auth/register` is rejected with `400 Bad Request` (`VALIDATION_ERROR` / `UnmappedMemberHandling.Disallow`) because `role` is not an allowed property on public registration, and valid registrations always receive `"role": "Customer"`.

---

## 3. Order Payload Field Check (`totalEtb` and `customerId`)

- **Request:** `POST /api/v1/orders` including `"totalEtb": 1.00` and `"customerId": 999` in the JSON body.
- **API Behavior:** Because `JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow` is enabled on `AddControllers()` (`CreateOrderRequest` has no `TotalEtb` or `CustomerId` properties), ASP.NET Core / `System.Text.Json` rejects the request with `400 Bad Request` (`VALIDATION_ERROR`: *"The request body contains invalid JSON or an unsupported value."*). Neither field is accepted or trusted from the client (`CustomerId` is derived from the authenticated JWT `sub` claim, and `TotalEtb` is calculated server-side in `OrderService.Place`).

---

## 4. CORS Named Origins & Module 3 Frontend Check

- **Configuration:** `Program.cs` uses named policy `FrontendPolicy` with `policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()` where `origins` comes from `Frontend:AllowedOrigins` (`http://localhost:5173`, `http://localhost:3000` in `appsettings.json`), never `AllowAnyOrigin()`.
- **Verification:** Configured for local frontend origins `http://localhost:5173` and `http://localhost:3000`; ready for Module 3 frontend preflight (`OPTIONS`) and cross-origin `GET`/`POST` calls.

---

## 5. Security Headers & `Server` Header Removal

- **Middleware (`Middleware/SecurityHeadersMiddleware.cs`):** Sets:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `Referrer-Policy: no-referrer`
  - `Content-Security-Policy: default-src 'self'; frame-ancestors 'none'`
- **`Server` Header Removed:** Configured `builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false)` and cleared `context.Response.Headers.Remove("Server")` in `SecurityHeadersMiddleware`.
- **Browser Network Tab Evidence:** Capture a screenshot showing all four security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Content-Security-Policy`) and absence of the `Server` header in the browser DevTools Network tab (save to `docs/security-headers-network.png` when running locally).

---

## 6. 2 MB Body Cap, Collection `MaxLength`, Page Size Clamping & 10 MB Test

- **2 MB Request Body Cap:** Configured `options.Limits.MaxRequestBodySize = 2 * 1024 * 1024` (`2,097,152` bytes) on Kestrel and `[RequestSizeLimit(2 * 1024 * 1024)]` on controllers/endpoints.
- **Collection `MaxLength`:** Added `[MaxLength(50)]` to `CreateOrderRequest.Items` (in addition to `[MaxLength(10)]` already on `RestaurantQuery.Areas`).
- **Page Size Clamping:** `RestaurantQuery.Limit` and `MenuQuery.Limit` are validated (`[Range(1, 50)]`) and clamped in `RestaurantService` (`Math.Clamp(limit, 1, 50)` and `Math.Max(page, 1)`).
- **10 MB Body Test Result:** Sending a 10 MB (`10,485,760`-byte) request body exceeds the 2 MB limit and is rejected with `413 Payload Too Large` (`413` status / `ProblemDetails` or Kestrel limit rejection).

---

## 7. JWT Signing Key in User Secrets

- **Action:** Removed `Jwt:SigningKey` from `appsettings.json` and moved it to .NET User Secrets (`dotnet user-secrets init` and `dotnet user-secrets set "Jwt:SigningKey" "<your-secret-key>"`).
- **Verification:** Confirmed `appsettings.json` contains no `Jwt:SigningKey` entry, and the application reads `Jwt:SigningKey` from configuration (`IConfiguration`) at startup.

---

## 8. Rate Limiting on Auth & Order Endpoints (`Retry-After`)

- **Configuration (`Program.cs`):** Added ASP.NET Core rate limiter (`AddRateLimiter`) with named policies:
  - `AuthRateLimit`: fixed window of `5` requests per `60` seconds per client partition.
  - `OrdersRateLimit`: fixed window of `20` requests per `60` seconds per client partition.
  - On rejection (`429 Too Many Requests`), `OnRejected` sets the `Retry-After` response header (in seconds, e.g., `"60"`) and writes an `ApiProblemDetails` (`429`, `RATE_LIMIT_EXCEEDED`) response.
- **Applied Endpoints:** `[EnableRateLimiting("AuthRateLimit")]` on `AuthController` actions and `[EnableRateLimiting("OrdersRateLimit")]` on `OrdersController` actions.
- **Exceeding Limit Result:** Exceeding the quota returns HTTP `429 Too Many Requests` with `Retry-After: 60` and an `application/problem+json` body (`"code": "RATE_LIMIT_EXCEEDED"`).

---

## 9. Day 13 Mini Project — Full API Security Pass & Checklist Audit

### Findings & Fixes Across the Whole API

- **Identity, Permission & Money Binding Audit:** Audited all request DTOs (`PublicRegisterRequest`, `RegisterRequest`, `LoginRequest`, `RefreshTokenRequest`, `LogoutRequest`, `ChangePasswordRequest`, `CreateOrderRequest`, `OrderLineRequest`, `UpdateOrderStatusRequest`, `MenuItemDto`). Confirmed no request DTO binds `Role`, `CustomerId`, `CourierId`, `RestaurantId` ownership override, `Paid`, or `TotalEtb` from client input. `UnmappedMemberHandling.Disallow` rejects unexpected JSON properties across all endpoints.
- **CORS Policy:** Bound `FrontendPolicy` to `Frontend:AllowedOrigins` (`http://localhost:5173`, `http://localhost:3000`) via `WithOrigins(origins)` in `Program.cs`. No wildcard or `AllowAnyOrigin` is used.
- **HSTS & Transport Security:** Added `app.UseHsts()` whenever `!app.Environment.IsDevelopment()` alongside `app.UseHttpsRedirection()`.
- **Four Security Headers & `Server` Header Removal:** `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and `Content-Security-Policy: default-src 'self'; frame-ancestors 'none'`, while Kestrel (`AddServerHeader = false`) and `SecurityHeadersMiddleware` (`Headers.Remove("Server")`) omit the `Server` header.
- **Body, Collection & Page Size Caps:** Kestrel limits request bodies to `2 MB` (`2 * 1024 * 1024` bytes) with `[RequestSizeLimit(2 * 1024 * 1024)]` on controllers; `CreateOrderRequest.Items` has `[MaxLength(50)]` and `RestaurantQuery.Areas` has `[MaxLength(10)]`; `RestaurantQuery.Limit`, `MenuQuery.Limit`, `RestaurantQuery.Page`, and `MenuQuery.Page` are validated (`[Range]`) and clamped via `Math.Clamp` / `Math.Max`.
- **Rate Limiting:** `AuthRateLimit` (5 req / 60s) and `OrdersRateLimit` (20 req / 60s) return HTTP `429` with `Retry-After: 60` and `ApiProblemDetails` (`RATE_LIMIT_EXCEEDED`).
- **Secret Hygiene & Key Rotation:** Removed `Jwt:SigningKey` and any hardcoded signing-key fallback from source/config so secrets live only in user secrets or environment variables (`Jwt:SigningKey` and `AdminApiKey`). If a secret was ever committed to Git history, rotate it immediately and scrub history (e.g., `git filter-repo` or BFG) before pushing.
- **No Stack Traces, Table Names, or PII in Responses/Logs:** Verified `ExceptionHandlingMiddleware` logs only exception type name and correlation ID while returning generic `500` `ApiProblemDetails`, `AuditActionFilter` redacts sensitive arguments and omits DTO serialization, and responses omit passwords, hashes, and internal schema names.

### Release Verification Checklist

- [x] Six threat-model questions answered in `SECURITY.md` (including items already safe)
- [x] No role, customer ID, paid flag, or money total accepted from request bodies
- [x] CORS configured with explicit origins from configuration (`Frontend:AllowedOrigins`)
- [x] HSTS enabled when not in Development (`!app.Environment.IsDevelopment()`)
- [x] Four security headers set (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Content-Security-Policy`) and `Server` header removed
- [x] Request body size (`2 MB`), collection sizes (`[MaxLength]`), and page/limit bounds (`[Range]` + clamping) enforced
- [x] Rate limits active on auth and order endpoints with `Retry-After` header on `429`
- [x] Signing key and secrets excluded from `appsettings.json` and source code; key rotation guidance recorded
- [x] No stack traces, database table names, or personal details exposed in error responses or logs

---

## 10. Day 14 File Upload & Storage Hardening Notes

- **Scoped External Storage & `.gitignore`:** `LocalFileStorage` is registered as `AddScoped<IFileStorage, LocalFileStorage>()` and writes outside the project directory (`../AddisEatsStorage` by default or `FileStorage:RootPath`), with `storage/`, `uploads/`, and `AddisEatsUploads/` listed in `.gitignore`.
- **Menu Item Photo Upload & Ownership:** `POST /api/v1/menu-items/{id}/photo` requires `VerifiedRestaurant` and `RestaurantOwnershipRequirement`, caps payloads at `5 MB` (`[RequestSizeLimit(5 * 1024 * 1024)]`), and documents all status responses (`201`, `400`, `401`, `403`, `404`, `413`, `415`, `500`).
- **Validation, Error Codes & Magic-Byte Signature Check:** Validates size (`FILE_TOO_LARGE`), extension allow-list (`.jpg`, `.jpeg`, `.png`, `.webp` -> `UNSUPPORTED_FILE_EXTENSION`), declared content type (`UNSUPPORTED_MEDIA_TYPE`), and file header magic bytes (`INVALID_FILE_SIGNATURE`). Renaming a text file to `.jpg` fails `INVALID_FILE_SIGNATURE` (`400`), while a valid JPEG with `FF D8 FF` succeeds (`201`).
- **Stream Rewind:** Omitting `stream.Position = 0` after reading header bytes leaves the stream at the end or past the header, causing a truncated or 0-byte file on disk; rewinding to `0` before `CopyToAsync` writes the complete image.
- **GUID Filenames, `Location` & Cache Headers:** Files are saved under a GUID filename (`{guid}{ext}`) while preserving `OriginalFileName` in metadata; `POST` returns `201 Created` with a `Location` header pointing to the read endpoint (`GET /api/v1/menu-items/{id}/photo` with `Cache-Control: public, max-age=86400`). Courier delivery confirmations (`POST`/`GET /api/v1/orders/{id}/confirmation-photo`) return `Cache-Control: private, no-store` and `Pragma: no-cache`.
- **Replacement Cleanup:** Saving a replacement photo deletes the previous file via `IFileStorage.DeleteAsync`, so uploading three times leaves only the latest file on disk.
