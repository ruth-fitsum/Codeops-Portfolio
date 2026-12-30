# AddisEats.Api — Day 6 Exercises

.NET 8 Web API extending the Day 5 restaurant API with route constraints, query-object binding, multi-area filtering, typed responses, order creation, and JSON serialization options.

## Run

```bash
dotnet restore
dotnet build
dotnet run
```

Open the Swagger URL printed by the app. Update the host/port in `AddisEats.Api.http` to match your local HTTPS URL.

## 1. Route constraints

All ID route segments use integer constraints:
- `/api/v1/restaurants/{id:int}`
- `/api/v1/restaurants/{id:int}/menu`
- `/api/v1/orders/{id:int}`

`GET /api/v1/restaurants/abc` does not match the integer route, so routing returns 404. It is not a model-binding failure and therefore does not produce 400.

## 2. Route parameter mismatch experiment

Temporarily change the action to:

```csharp
[HttpGet("{restaurantId:int}")]
public ActionResult<RestaurantDto> GetOne(int id)
```

The route template's `restaurantId` no longer matches the action argument `id`. The compiler does not report an error because route-template names are strings interpreted by ASP.NET Core at runtime, not C# symbols checked by the compiler. The `id` argument will not receive the route value and will normally remain its default value (`0`); the lookup then returns 404.

Restore the correct matching names:

```csharp
[HttpGet("{id:int}")]
public ActionResult<RestaurantDto> GetOne(int id)
```

## 3–4. Query object and multiple areas

`RestaurantQuery` has `Area`, `Areas`, `MaxFeeEtb`, `Page`, and `Limit`. The controller binds the query string once:

```csharp
public ActionResult<IReadOnlyList<RestaurantDto>> GetAll(
    [FromQuery] RestaurantQuery query)
```

It passes the same object to `IRestaurantService.Search(query)` without rebuilding it.

Examples:

```text
/api/v1/restaurants?areas=Bole&areas=Piassa
/api/v1/restaurants?maxFeeEtb=45
/api/v1/restaurants?areas=Bole&areas=Piassa&maxFeeEtb=45&page=1&limit=10
/api/v1/restaurants
```

ASP.NET Core binds repeated `areas` keys into the list. The service filters using OR semantics: a restaurant matches if its area is Bole OR Piassa. When the list is empty, the service does not apply an area filter and returns restaurants from all areas.

## 5. Ambiguous route experiment

Temporarily add a second GET action to `RestaurantsController` with the same route template and HTTP method:

```csharp
[HttpGet("{id}")]
public IActionResult GetByNumber(int id) => Ok();
```

Keep the existing GET action at the same route template. The application may start successfully; when a request matches both endpoints, endpoint routing throws an `AmbiguousMatchException`, because more than one endpoint matches the request. This is generally a request-time routing exception, not necessarily a startup exception. The exact exception text and stack trace vary by ASP.NET Core version and environment.

**Fix A — add a constraint:** use `{id:int}` on the numeric-ID route and a different constrained route for another identifier type, such as `{slug:alpha}`. Constraints ensure the same request does not match both templates.

**Fix B — use a distinct literal path:** keep the ID route as `/restaurants/{id:int}` and move the other action to `/restaurants/featured` or `/restaurants/by-name/{name}`. Literal path segments make endpoint intent distinct.

Do not leave the deliberately ambiguous routes in the final application.

## 6. Typed action result and Swagger

`GetOne` returns `ActionResult<RestaurantDto>`. This communicates the success response type to API tooling and Swagger/OpenAPI, rather than describing the successful body only as a generic response.

To complete the requested comparison:
1. Temporarily change the method return type to `IActionResult`.
2. Build/run and open Swagger. Capture the GET `/api/v1/restaurants/{id}` response schema.
3. Change it to `ActionResult<RestaurantDto>`.
4. Refresh Swagger and capture the response schema again.

The typed version should expose `RestaurantDto` as the 200 response body schema. Screenshots must be captured from your own running Swagger UI; they are not fabricated or included in this archive.

## 7. Orders endpoints

- `GET /api/v1/orders/{id:int}` returns an order or 404.
- `POST /api/v1/orders` validates the request, creates an order, and returns `201 Created` using `CreatedAtAction`.

The POST response includes a `Location` header pointing to the newly created order resource, such as `/api/v1/orders/2`. The ID depends on the current in-memory order list.

The sample order service is in-memory; created orders are lost when the application restarts.

## 8. JSON serialization

`Program.cs` configures:
- camelCase property names (`CustomerName` becomes `customerName`);
- omission of null-valued properties;
- enums serialized as strings (for example, `Pending` instead of its numeric value).

Example order response when `DeliveryInstructions` is null:

```json
{
  "id": 1,
  "customerName": "Abel",
  "restaurantId": 1,
  "deliveryArea": "Bole",
  "totalEtb": 500,
  "status": "Confirmed"
}
```

The `deliveryInstructions` property is omitted because its value is null. Before these options, the default ASP.NET Core JSON serializer typically uses camelCase already, includes null properties, and serializes enums numerically unless configured otherwise. To record your own before/after evidence, temporarily remove the three JSON options, call GET `/api/v1/orders/1`, save the response, restore the options, and repeat.

## Git

```bash
git add .
git commit -m "feat: add query binding and order endpoints"
git push
```

The project source includes the fixed route definitions. Experiments that deliberately break route matching are documented here but are not left active.
