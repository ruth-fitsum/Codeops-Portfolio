# Addis Eats API — Day 12 Authorization & Policies

## Temporary Signing Key Notice (Day 63)

> **Temporary Configuration Warning:** The `Jwt:SigningKey` value in `appsettings.json` is a **temporary development key until Day 63**, when production key management / secret rotation is introduced. Do not use this key in production.

## Endpoint Permission Matrix

| Endpoint | Method | Anonymous | Customer | Restaurant (Verified) | Courier | Notes |
|---|---|---|---|---|---|---|
| `/api/v1/auth/register` | `POST` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public registration endpoint |
| `/api/v1/auth/login` | `POST` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public login endpoint |
| `/api/v1/auth/refresh` | `POST` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public refresh token rotation endpoint |
| `/api/v1/auth/logout` | `POST` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public logout revocation endpoint |
| `/api/v1/auth/change-password` | `POST` | No (`401`) | Yes | Yes | Yes | Requires authenticated user; revokes all user refresh tokens |
| `/api/v1/restaurants` | `GET` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public catalog browse endpoint |
| `/api/v1/restaurants/{id}` | `GET` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public restaurant lookup endpoint |
| `/api/v1/restaurants/{id}/menus` | `GET` | Yes (`[AllowAnonymous]`) | Yes | Yes | Yes | Public menu lookup endpoint |
| `/api/v1/restaurants/{id}/menus` | `POST` | No (`401`) | No (`403`) | Yes (`[Authorize(Roles = "Restaurant")]` + `VerifiedRestaurant` policy) | No (`403`) | Courier receives `403 Forbidden` |
| `/api/v1/orders/{id}` | `GET` | No (`401`) | Owner only (`200` / `403`) | Matching restaurant only (`200` / `403`) | No (`403`) | Evaluated via `IAuthorizationService` (`OrderOwnerHandler` + `RestaurantOrderHandler`) |
| `/api/v1/orders` | `POST` | No (`401`) | Yes | Yes | Yes | Authenticated order creation |
| `/api/v1/orders/{id}` | `PATCH` | No (`401`) | Yes | Yes | Yes | Authenticated order status update |
| `/admin/dashboard` | `GET` | No (`401`) | Authenticated (`200` with API key) | Authenticated (`200` with API key) | Authenticated (`200` with API key) | Protected by `FallbackPolicy` + `/admin` `ApiKeyMiddleware` |
