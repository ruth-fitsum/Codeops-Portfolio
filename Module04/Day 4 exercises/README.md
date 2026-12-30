# AddisEats.Api — Day 4

ASP.NET Core 8 Web API using controllers. The sample includes health, dependency injection, payment-provider selection, options binding, and a protected endpoint.

## Run

```bash
dotnet restore
dotnet run
```

When running locally in Development, open the Swagger URL printed in the terminal. It is normally `https://localhost:<HTTPS_PORT>/swagger` (or `http://localhost:<HTTP_PORT>/swagger`). **Replace this placeholder with your actual URL and commit it to this README after running the app.**

## Endpoints

- `GET /api/v1/health` — health status, injected clock time, environment.
- `GET /api/v1/delivery/options` — bound delivery settings.
- `POST /api/v1/payments?amountEtb=250` — demonstrates the selected payment provider.
- `GET /api/v1/protected` — requires header `X-Api-Key: addis-eats-demo-key`.

## Exercise notes

1. This project uses controller-based routing (`AddControllers` and `MapControllers`) and Swashbuckle. Delete any template WeatherForecast files if you scaffolded from the CLI. Run it and paste the real Swagger URL above.
2–3. `HealthController` receives `IClock` and `IWebHostEnvironment` through constructor injection. For the real clock implementation, change the clock registration to `builder.Services.AddSingleton<IClock, SystemClock>();`.
4. For lifetime comparison, change that registration to one of these in turn, keeping `CapturedClock`:
   - `builder.Services.AddTransient<IClock, CapturedClock>();`
   - `builder.Services.AddScoped<IClock, CapturedClock>();`
   - `builder.Services.AddSingleton<IClock, CapturedClock>();`

   Call `GET /api/v1/health` twice in separate HTTP requests. Transient and scoped instances are recreated for each request in this controller scenario, so the captured time changes between requests; singleton is reused, so its captured time stays the same. Scoped and transient differ when resolving multiple times within a single request: scoped reuses one instance per request, transient creates a new instance per resolution.
5. Switch providers by changing only the registration line in `Program.cs` from `TeleBirrProvider` to `CbeBirrProvider`. `PaymentsController` remains unchanged.
6. `DeliveryOptions` binds to the `Delivery` section in `appsettings.json`; call `GET /api/v1/delivery/options`.
7. To reproduce the missing-registration error, temporarily remove `builder.Services.AddScoped<IOrderAudit, OrderAudit>();`, then request `GET /api/v1/protected` with the valid demo key. The exception should identify the unresolved service type `IOrderAudit` while activating `ProtectedController` (exact wording can vary by runtime/version). Restore the registration afterward. Record the full exception from your own terminal output here:

   **Observed exception:** _Paste the full exception here after running._

   **One-line finding:** The message identifies the service that the dependency-injection container cannot resolve.

8. Temporarily put `app.UseAuthorization();` before `app.UseAuthentication();` and request the protected endpoint with the valid API key. Authentication must establish the user before authorization evaluates the `[Authorize]` requirement; restore the correct order: `UseAuthentication()` then `UseAuthorization()`.

## Important

The demo API key is for local learning only. Do not use it as real authentication or deploy it to production. This environment did not have the .NET SDK installed when the ZIP was prepared, so compilation and runtime observations must be verified locally.
