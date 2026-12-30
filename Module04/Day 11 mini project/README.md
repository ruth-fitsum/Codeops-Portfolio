# Addis Eats API — Day 11 Mini Project

Adds JWT bearer authentication, user registration/login/refresh/logout, single-use refresh token rotation, and refresh-token revocation on password change to the **Addis Eats API** (.NET 8).

## Temporary Signing Key Notice (Day 63)

> **Temporary Configuration Warning:** The `Jwt:SigningKey` value in `appsettings.json` is a **temporary development key until Day 63**, when production key management / secret rotation is introduced. Do not use this key in production.

## Summary of Day 11 Mini Project Features

- **User & Refresh Token Models:** `User` with Ethiopian mobile validation (`[EthiopianMobile]`), display `Name`, `PasswordHasher<User>` salted `PasswordHash`, and `UserRole` (`Customer`, `Restaurant`, `Courier`); `RefreshToken` tracked with `ExpiresAtUtc`, `IsRevoked`, `RevokedAtUtc`, and `ReplacedBy`.
- **Auth Endpoints:** `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout`, and `[Authorize] POST /api/v1/auth/change-password`.
- **Access & Refresh Tokens:** 15-minute JWT access token carrying `sub`, `jti`, `name`, and `role` (with no PII), paired with a 14-day single-use opaque refresh token. Changing a password revokes all active refresh tokens for that user.
- **Validation & Pipeline:** All four token validations enabled (`ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`) with `ClockSkew = TimeSpan.FromSeconds(30)`. `[Authorize]` is applied to all non-public endpoints (`OrdersController`, `AdminController`, and `POST /api/v1/auth/change-password`) with `401` documented. Unauthenticated requests return `401` rather than `500`.
- **Privacy & Logging:** Passwords, hashes, and tokens are never returned in responses or written to logs at any level.
