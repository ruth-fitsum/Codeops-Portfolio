# Addis Eats — Day 3 Exercises

A .NET 8 console application demonstrating optional and named arguments, switch expressions, method overloading, init-only and computed properties, records, LINQ, interfaces, and exception handling.

## Run

From this folder, with the .NET 8 SDK installed:

```bash
dotnet restore
dotnet build
dotnet run
```

## Project layout

- `AddisEats.Fundamentals/` contains Exercises 1–2.
- `AddisEats.Catalog/` contains Exercises 3–7, using the `AddisEats.Catalog` namespace and one type per file.
- `Exercise2_ReturnTypeOnly_Error.txt` records the intentional compiler error for an overload that differs only by return type. It is kept outside the C# compilation so the project can build.

The LINQ exercise uses a sample list of 25 orders so page 3 (10 orders per page) can be demonstrated. All monetary values use `decimal`.
