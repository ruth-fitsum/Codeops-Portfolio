# AddisEats.OrderBook

A .NET 8 console application for a restaurant menu, customer orders, and order-book reports.

## Features

- `MenuItem` and `OrderLine` are records.
- `Order` stores its customer, area, order lines, and computed total.
- `OrderBook` stores orders and provides LINQ-based methods for area filtering, descending total sorting, total revenue, busiest category, and pagination.
- Non-positive menu prices and order quantities throw `ArgumentException`.
- Empty order books return `null` for the busiest category.
- Pagination is one-based, five orders per page, and follows insertion order.

## Busiest category definition

The busiest category is the category with the greatest total quantity of items ordered. If categories tie, the alphabetically first category is returned.

## Run

Requires the .NET 8 SDK. From this directory:

```bash
dotnet restore
dotnet build
dotnet run
```

All monetary values use `decimal`, and monetary literals use the `m` suffix.
