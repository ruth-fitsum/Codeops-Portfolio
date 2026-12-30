# AddisEats.Api — Day 5 Mini Project

A .NET 8 controller-based Web API for restaurant discovery and menu browsing.

## Architecture

```text
AddisEats.Api/
├── Controllers/
├── DTOs/
├── Models/
├── Services/
├── AddisEats.Api.http
├── Program.cs
├── appsettings.json
└── AddisEats.Api.csproj
```

- **Models:** internal application entities.
- **DTOs:** explicit API response contracts.
- **Services:** seeded data and restaurant query logic.
- **Controllers:** HTTP routes and response status codes.

## Run locally

```bash
dotnet restore
dotnet build
dotnet run
```

Open the Swagger URL printed by the application, normally `https://localhost:<port>/swagger`.

## Endpoints

| Method | Route | Success | Not found |
|---|---|---|---|
| GET | `/api/v1/restaurants?area=Bole&page=1&limit=5` | 200 | — |
| GET | `/api/v1/restaurants/{id}` | 200 | 404 |
| GET | `/api/v1/restaurants/{id}/menu` | 200 | 404 |

`page` starts at 1. `limit` defaults to 5 and is restricted to 1–50. Area matching is case-insensitive.

## Seeded data

There are twelve restaurants across four areas, unevenly distributed:
- Bole: 4
- Kazanchis: 3
- Piassa: 2
- CMC: 3

Every seeded restaurant has six menu items (72 menu items total). Prices and delivery fees use `decimal` values in ETB.

## DTO boundary

`Restaurant` includes `OwnerPhone` and `CommissionRate` as internal fields. `RestaurantDto` exposes only `Id`, `Name`, `Area`, and `DeliveryFee`. The controller returns `RestaurantDto` using `RestaurantMappingExtensions.ToDto()`; it does not return the entity directly.

## Menu lookup behavior

The service returns:
- `null` if the restaurant ID does not exist. The controller returns `404 Not Found`.
- An empty list if an existing restaurant has no menu items. The controller returns `200 OK` with `[]`.

All twelve seeded restaurants currently have six menu items, so the empty-list path is implemented for future data changes but is not represented by the current seed set.

## CORS

`appsettings.json` allows the default Vite origin `http://localhost:5173` and `http://localhost:3000`. Change `Frontend:AllowedOrigins` to the exact origin used by your frontend. The CORS policy is applied before authorization and controller endpoints.

Example frontend fetch:

```javascript
const response = await fetch(
  "https://localhost:7001/api/v1/restaurants?page=1&limit=5"
);
if (!response.ok) throw new Error(`API error: ${response.status}`);
const restaurants = await response.json();
```

Use the actual API HTTPS port printed by `dotnet run`. If required, trust the development HTTPS certificate:

```bash
dotnet dev-certs https --trust
```

## Git commits

Make the scaffold commit before adding feature files:

```bash
git init
git add .
git commit -m "chore: scaffold Addis Eats API"
```

After adding the implementation and HTTP requests:

```bash
git add .
git commit -m "feat: add restaurant read API"
```

Then connect and push to your GitHub repository:

```bash
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/AddisEats.Api.git
git push -u origin main
```

Replace the placeholder with your repository URL. Do not commit `bin/` or `obj/`.

## Frontend screenshot

Run the API and your React frontend. Confirm that the React page fetches and renders the live restaurant response, then capture a screenshot in your own browser. The screenshot is intentionally not fabricated or included in this source archive.
