# AddisEats.Api — Day 6 Mini Project

.NET 8 Web API with constrained routes, a bound restaurant query object, consistent collection envelopes, and order create/read/status endpoints.

## Run
```bash
dotnet restore
dotnet build
dotnet run
```
Open the Swagger URL printed by the application. Update the host/port in `AddisEats.Api.http` to match your local URL.

## Four-folder structure
- `Controllers`: HTTP endpoints and status codes.
- `DTOs`: query/request/response contracts and collection envelope.
- `Models`: Restaurant, MenuItem and Order entities.
- `Services`: restaurant search and in-memory order operations.

## Routes
| Method | Route | Result |
|---|---|---|
| GET | `/api/v1/restaurants` | 200 collection envelope |
| GET | `/api/v1/restaurants/{id:int}` | 200 DTO / 404 |
| GET | `/api/v1/restaurants/{id:int}/menu` | 200 collection envelope / 404 |
| GET | `/api/v1/orders/{id:int}` | 200 DTO / 404 |
| POST | `/api/v1/orders` | 201 DTO + Location / 400 |
| PATCH | `/api/v1/orders/{id:int}/status` | 200 DTO / 400 / 404 |

All ID route segments use `:int`; no unconstrained ID route exists. `/restaurants/abc` and `/orders/abc` fail route matching and return 404.

## RestaurantQuery
Bound using `[FromQuery]` and passed unchanged into `IRestaurantService.Search`.
- `Area`: optional single area.
- `Areas`: repeated query values, e.g. `?areas=Bole&areas=Piassa`.
- `MaxFeeEtb`: optional upper delivery fee (`decimal?`).
- `Page`: defaults to 1.
- `Limit`: defaults to 5.

Absent filters are not treated as zero. With no area supplied, the service returns restaurants from every area. Repeated areas use OR semantics. `Page` and `Limit` are pagination controls, not filters, and are validated as positive values.

## Shared collection envelope
Both restaurant search and restaurant menu return `CollectionResponse<T>` with the same fields:
```json
{
  "items": [],
  "page": 1,
  "limit": 5,
  "totalCount": 0,
  "totalPages": 0
}
```
The same shape is used for every collection endpoint.

## Orders
POST creates an order and returns `CreatedAtAction(nameof(GetOne), new { id = created.Id }, dto)`. This produces 201 Created and a `Location` header targeting `GET /api/v1/orders/{id}`. Use the actual ID from the header when following the link. PATCH updates the order's enum status.

The order store is a singleton in-memory service so a created order can be retrieved and updated while the process remains running. Restarting the app resets the data.

## JSON
`Program.cs` sets camelCase property names, omits null-valued properties, and serializes enums as strings.

## Swagger
Each controller action has `ProducesResponseType` metadata for its response DTO/envelope and relevant error statuses. Swagger is enabled in Development.

## CORS
`Frontend:AllowedOrigins` allows `http://localhost:5173` and `http://localhost:3000`. Add the exact origin of your frontend if different.

## Git
```bash
git add .
git commit -m "feat: add order status workflow and collection envelopes"
git push
```
