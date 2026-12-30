# AddisEats.Exercises

Console exercises for CodeOps Module 4 — .NET track.

## Before running

1. Install the .NET 8 SDK (or a newer SDK that can target `net8.0`).
2. Open a terminal in the `AddisEats.Exercises` folder.
3. Run:

```bash
dotnet --info
```

Copy the complete output into `environment.txt`. If the command fails, record the exact command and error shown on your computer. The included `environment.txt` records the permission error encountered in the environment where this ZIP was prepared; it is not a report about your computer.

## Personalize the first line

Open `Program.cs` and replace:

```csharp
private const string StudentName = "Your Name";
```

with your own name.

## Run the exercises

From the folder containing `AddisEats.Exercises.csproj`:

```bash
dotnet run
```

The program runs exercises 2–7 and then asks for an ETB amount for exercise 8.

### Exercise 8 test

When prompted, enter:

```text
four hundred
```

Expected response:

```text
Invalid amount. Enter a number greater than zero.
```

The program uses `decimal.TryParse`, so invalid text is rejected without crashing. Also test a valid amount such as `1250.5` and invalid values such as `0` or `-10`.

## Notes

- The date is generated at runtime in `dd MMM yyyy` format.
- Currency calculations use `decimal`.
- The primitive-type section demonstrates all 13 C# built-in primitive types.
- The receipt uses width-10, right-aligned `N2` formatting.
