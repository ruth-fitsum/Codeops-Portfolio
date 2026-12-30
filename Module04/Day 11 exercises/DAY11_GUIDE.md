# Addis Eats API — Day 11 Exercise Guide & Answers

This folder contains the complete Day 11 solution for the **Addis Eats API** (.NET 8):
- `Models/User.cs` & `Models/RefreshToken.cs`: `User` entity with `MobileNumber` (`[EthiopianMobile]`), `PasswordHash`, `UserRole` (`Customer`, `Restaurant`, `Courier`), and `RefreshToken` record/entity for rotation and revocation.
- `Services/AuthService.cs`: Seeds a Customer (`0911000001`), a Restaurant (`0911000002`), and a Courier (`0911000003`) using `PasswordHasher<User>`. Handles registration, login (15-minute JWT access token + 14-day opaque refresh token), refresh rotation, and logout revocation.
- `Controllers/AuthController.cs`: Exposes `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, and `POST /api/v1/auth/logout`.
- `Program.cs` & `Controllers/OrdersController.cs`: Configures `AddJwtBearer` with all four validations enabled (`ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`) and `ClockSkew = TimeSpan.FromSeconds(30)`, places `UseAuthentication()` after `UseRouting()` and before `UseAuthorization()`, and protects `OrdersController` with `[Authorize]` and `401` response metadata.
