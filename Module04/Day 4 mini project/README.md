# Addis Eats Menu API

A .NET 8 controller-based Web API exposing an in-memory Addis Eats menu service.

## Run

Install the .NET 8 SDK, then run from this folder:

```bash
dotnet restore
dotnet build
dotnet run
```

Open Swagger at the HTTPS URL printed by `dotnet run`, followed by `/swagger` (for example, `https://localhost:7001/swagger`). Your local port may differ.

## Endpoints

| Method | Route | Purpose | Status |
|---|---|---|---|
| GET | `/api/v1/menu` | List items; optional `category` and `pageSize` query parameters | 200 |
| GET | `/api/v1/menu/{id}` | Get one item | 200 or 404 |
| POST | `/api/v1/menu` | Create an item | 201 or 400 |

`Menu:DefaultPageSize` is configured in `appsettings.json` and injected through `IOptions<MenuOptions>`.

## Test in Swagger

1. `GET /api/v1/menu` — returns the seeded menu.
2. `GET /api/v1/menu?category=Vegan` — filters by category.
3. `GET /api/v1/menu/1` — returns an item (200).
4. `GET /api/v1/menu/9999` — returns 404.
5. `POST /api/v1/menu` with a positive price — returns 201 and a `Location` header.
6. `POST /api/v1/menu` with `price: 0` or a negative price — returns 400.

Example POST body:

```json
{
  "name": "Beyaynet",
  "category": "Vegan",
  "price": 180.50
}
```

All ETB prices use C# `decimal`; no money value uses `double`. `IMenuService` is registered as scoped and injected into the controller. The controller does not construct the service. Data is held in memory and resets when the API restarts.

Do not commit generated `bin/` or `obj/` folders.
