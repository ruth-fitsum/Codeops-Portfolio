# Addis Eats API — Day 12 Mini Project (Complete Permission Model)

## Temporary Signing Key Notice (Day 63)

> **Temporary Configuration Warning:** The `Jwt:SigningKey` value in `appsettings.json` is a **temporary development key until Day 63**, when production key management / secret rotation is introduced. Do not use this key in production.

## Complete Endpoint Permission Matrix

| Endpoint | Method | Anonymous | Customer | Restaurant | Courier | Enforcement & Resource Handler |
|---|---|---|---|---|---|---|
| `/api/v1/auth/register` | `POST` | Allowed (`201`) | Allowed (`201`) | Allowed (`201`) | Allowed (`201`) | `[AllowAnonymous]` |
| `/api/v1/auth/login` | `POST` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | `[AllowAnonymous]` |
| `/api/v1/auth/refresh` | `POST` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | `[AllowAnonymous]` |
| `/api/v1/auth/logout` | `POST` | Allowed (`204`) | Allowed (`204`) | Allowed (`204`) | Allowed (`204`) | `[AllowAnonymous]` |
| `/api/v1/auth/change-password` | `POST` | Denied (`401`) | Own only (`204`) | Own only (`204`) | Own only (`204`) | `[Authorize(Roles = "Customer,Restaurant,Courier")]` + JWT `sub` user lookup |
| `/api/v1/restaurants` | `GET` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | `[AllowAnonymous]` |
| `/api/v1/restaurants/{id}` | `GET` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | `[AllowAnonymous]` |
| `/api/v1/restaurants/{id}/menus` | `GET` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) | `[AllowAnonymous]` |
| `/api/v1/restaurants/{id}/menus` | `POST` | Denied (`401`) | Denied (`403`) | Own restaurant (`201` if `verified=true`; else `403`) | Denied (`403`) | `[Authorize(Roles = "Restaurant")]` + `VerifiedRestaurant` policy + `RestaurantOwnerHandler` (`Forbid()` on failure) |
| `/api/v1/restaurants/{id}/menus/{menuItemId}` | `PUT` | Denied (`401`) | Denied (`403`) | Own restaurant (`200` if `verified=true`; else `403`) | Denied (`403`) | `[Authorize(Roles = "Restaurant")]` + `VerifiedRestaurant` policy + `RestaurantOwnerHandler` (`Forbid()` on failure) |
| `/api/v1/orders` | `GET` | Denied (`401`) | Own only (`200`) | Own restaurant (`200`) | Own assigned (`200`) | `[Authorize(Roles = "Customer,Restaurant,Courier")]` + `OrderReadOwnerHandler` / `OrderReadRestaurantHandler` / `OrderReadCourierHandler` |
| `/api/v1/orders/{id}` | `GET` | Denied (`401`) | Own only (`200` / `403`) | Own restaurant (`200` / `403`) | Own assigned (`200` / `403`) | `[Authorize(Roles = "Customer,Restaurant,Courier")]` + `OrderReadRequirement` handlers (`Forbid()` on failure) |
| `/api/v1/orders` | `POST` | Denied (`401`) | Own only (`201`) | Denied (`403`) | Denied (`403`) | `[Authorize(Roles = "Customer")]` (`CustomerId` bound from JWT `sub`) |
| `/api/v1/orders/{id}` | `PATCH` | Denied (`401`) | Own only (`Cancelled` -> `204` / `403`) | Own restaurant (`Confirmed`/`Preparing`/`Cancelled` -> `204` / `403`) | Own assigned (`OutForDelivery`/`Delivered` -> `204` / `403`) | `[Authorize(Roles = "Customer,Restaurant,Courier")]` + `OrderUpdateCustomerHandler` / `OrderUpdateRestaurantHandler` / `OrderUpdateCourierHandler` (`Forbid()` on failure) |
| `/admin/dashboard` | `GET` | Denied (`401`) | Denied (`401` without `X-Api-Key`) | Denied (`401` without `X-Api-Key`) | Denied (`401` without `X-Api-Key`) | `FallbackPolicy` (`RequireAuthenticatedUser`) + `/admin` `ApiKeyMiddleware` |

## Security & Authorization Guarantees

- **Controller-Level Protection & FallbackPolicy:** Every controller has `[Authorize]`, `FallbackPolicy` requires an authenticated user by default, and only the public catalog/auth endpoints opt out with explicit `[AllowAnonymous]`.
- **Named Role + Claim Policy (`VerifiedRestaurant`):** Combines `RequireAuthenticatedUser()`, `RequireRole("Restaurant")`, and `RequireClaim("verified", "true")` for menu creation and editing.
- **Resource-Based Handlers & `Forbid()`:** Every `"Own only"` and `"Own restaurant"` rule is backed by an `IAuthorizationHandler` (`OrderReadOwnerHandler`, `OrderReadRestaurantHandler`, `OrderReadCourierHandler`, `OrderUpdateCustomerHandler`, `OrderUpdateRestaurantHandler`, `OrderUpdateCourierHandler`, and `RestaurantOwnerHandler`), and every authorization failure returns `Forbid()` (`403 Forbidden`) rather than `Unauthorized()` (`401`).
- **OpenAPI / Swagger Documentation:** Every protected endpoint declares `[ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]` and `[ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]`.
