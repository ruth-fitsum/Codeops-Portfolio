# AddisEats.TopUp

A .NET 8 console application that processes five customer top-ups in one run.

## Features

- Collects a customer name, mobile network, and top-up amount for five customers.
- Accepts Ethio Telecom and Safaricom bonus rates, and applies 0% to other network names.
- Applies a 5% bonus for Ethio Telecom and a 3% bonus for Safaricom.
- Adds an extra ETB 20 when the original top-up is ETB 1,000 or more.
- Rejects amounts that are not numeric, are zero or negative, or exceed ETB 5,000.
- Uses decimal for all money values.
- Uses a switch expression for the network bonus rate.
- Prints aligned customer rows and a grand-total row.
- Handles empty text and end-of-input without an unhandled null-input error.

## Requirements

- .NET 8 SDK

## Run

Open a terminal in this folder and execute:

```bash
dotnet restore
dotnet build
dotnet run
```

## Input notes

Enter amounts using a period as the decimal separator, for example `1250` or `1250.50`.
Network matching is case-insensitive. Any non-empty network other than Ethio Telecom or Safaricom receives no percentage bonus.

If the input stream ends before all five transactions are entered, the application exits safely and does not print a partial report.
