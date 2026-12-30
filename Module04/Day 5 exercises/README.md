# AddisEats.Api — Day 5

A beginner-friendly .NET 8 Web API for browsing Addis Eats restaurants and their menus.

## Project structure

- `Controllers/` — HTTP routes and status-code decisions.
- `DTOs/` — response shapes returned to API clients.
- `Models/` — application entities.
- `Services/` — restaurant search, lookup, and seeded data.

## Run

```bash
dotnet restore
dotnet build
dotnet run
```

Open the Swagger URL printed by `dotnet run` (usually `https://localhost:<port>/swagger`).

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/v1/restaurants` | Search and paginate restaurants |
| GET | `/api/v1/restaurants/{id}/menu` | Get a restaurant's menu |

Examples:

```text
GET /api/v1/restaurants
GET /api/v1/restaurants?area=Bole
GET /api/v1/restaurants?page=2&limit=5
GET /api/v1/restaurants?area=CMC&page=1&limit=2
GET /api/v1/restaurants/7/menu
GET /api/v1/restaurants/999/menu
```

`page` starts at 1. `limit` defaults to 5 and must be between 1 and 50.

## Seed data

Twelve sample restaurants are seeded in four areas, unevenly distributed:
- Bole: 4
- Kazanchis: 3
- Piassa: 2
- CMC: 3

Restaurant ID 7 (Mekdes Coffee House) and ID 12 (Family Oven) intentionally have no menu items.

## DTO privacy check

`Restaurant` contains `OwnerPhone` and `CommissionRate`. `RestaurantDto` contains only `Id`, `Name`, `Area`, and `DeliveryFee`. The controller maps entities to DTOs using `ToDto()`, so the two internal properties are not serialized in restaurant-list responses.

## Empty menu versus missing restaurant

- Existing restaurant with no menu: `200 OK` and `[]`.
- Restaurant ID not found: `404 Not Found`.

An empty collection means the restaurant exists but has no menu items; `null` from the service means the restaurant itself does not exist.

## CORS and React

`appsettings.json` allows these development origins:
- Vite React: `http://localhost:5173`
- React/Next development server: `http://localhost:3000`

If your frontend uses another origin, add its exact scheme, host, and port to `Frontend:AllowedOrigins`. The API uses the named `FrontendPolicy` CORS policy.

Example frontend request:

```javascript
const response = await fetch("https://localhost:7001/api/v1/restaurants?page=1&limit=5");
if (!response.ok) {
  throw new Error(`API request failed: ${response.status}`);
}
const restaurants = await response.json();
```

Replace the example API port with the HTTPS port shown by your own `dotnet run` output. If your browser reports a development HTTPS certificate error, trust the local .NET development certificate with `dotnet dev-certs https --trust`.

## Suggested Git workflow

After scaffolding and adding the four folders, make the first commit:

```bash
git init
git add .
git commit -m "chore: scaffold Addis Eats API"
```

After adding `AddisEats.Api.http`, commit it:

```bash
git add AddisEats.Api.http
git commit -m "test: add restaurant API HTTP requests"
```

Connect your GitHub repository and push:

```bash
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/AddisEats.Api.git
git push -u origin main
```

Replace `YOUR-USERNAME` with your GitHub username. Do not commit `bin/` or `obj/`.

## Screenshot task

Run the API and your React app locally. Open the React page that fetches and renders the restaurant list, then capture a screenshot showing the browser page with the restaurant data. The screenshot must come from your own running React app; this project archive cannot capture your local browser session.
