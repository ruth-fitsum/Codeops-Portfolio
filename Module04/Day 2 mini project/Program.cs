using System;
using System.Collections.Generic;
using System.Globalization;

namespace AddisEats.TopUp;

public class TopUp
{
    public string CustomerName { get; set; } = string.Empty;
    public string Network { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PercentageBonus { get; set; }
    public decimal ExtraBonus { get; set; }
    public decimal TotalCredited { get; set; }
}

internal class Program
{
    private const int NumberOfTopUps = 5;
    private const decimal MaximumTopUp = 5000m;
    private const decimal ExtraBonusThreshold = 1000m;
    private const decimal ExtraBonusAmount = 20m;

    private static void Main()
    {
        List<TopUp> topUps = new List<TopUp>();

        Console.WriteLine("========================================");
        Console.WriteLine("       ADDIS EATS - TOP-UP SYSTEM");
        Console.WriteLine("========================================");
        Console.WriteLine("Process five customer top-ups.");
        Console.WriteLine();

        for (int i = 0; i < NumberOfTopUps; i++)
        {
            Console.WriteLine($"Customer {i + 1}");
            Console.WriteLine("--------------------");

            Console.Write("Enter customer name: ");
            string? customerName = ReadRequiredText();

            if (customerName == null)
            {
                Console.WriteLine("\nInput ended. Application stopped safely.");
                return;
            }

            Console.Write("Enter network: ");
            string? network = ReadRequiredText();

            if (network == null)
            {
                Console.WriteLine("\nInput ended. Application stopped safely.");
                return;
            }

            decimal amount;

            while (true)
            {
                Console.Write("Enter top-up amount (ETB): ");
                string? input = Console.ReadLine();

                if (input == null)
                {
                    Console.WriteLine("\nInput ended. Application stopped safely.");
                    return;
                }

                if (!decimal.TryParse(
                    input,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out amount))
                {
                    Console.WriteLine("Invalid amount. Please enter a number.");
                    continue;
                }

                if (amount <= 0m || amount > MaximumTopUp)
                {
                    Console.WriteLine(
                        "Amount must be greater than 0 and not exceed 5,000 ETB.");
                    continue;
                }

                break;
            }

            decimal bonusRate = network.Trim().ToLowerInvariant() switch
            {
                "ethio telecom" => 0.05m,
                "safaricom" => 0.03m,
                _ => 0m
            };

            decimal percentageBonus = amount * bonusRate;

            decimal extraBonus = amount >= ExtraBonusThreshold
                ? ExtraBonusAmount
                : 0m;

            decimal totalCredited = amount + percentageBonus + extraBonus;

            TopUp topUp = new TopUp
            {
                CustomerName = customerName,
                Network = network.Trim(),
                Amount = amount,
                PercentageBonus = percentageBonus,
                ExtraBonus = extraBonus,
                TotalCredited = totalCredited
            };

            topUps.Add(topUp);

            Console.WriteLine("Top-up recorded successfully.");
            Console.WriteLine();
        }

        PrintReport(topUps);
    }

    private static string? ReadRequiredText()
    {
        while (true)
        {
            string? input = Console.ReadLine();

            if (input == null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.Write("Input cannot be empty. Try again: ");
        }
    }

    private static void PrintReport(List<TopUp> topUps)
    {
        decimal grandTotalAmount = 0m;
        decimal grandTotalBonus = 0m;
        decimal grandTotalExtra = 0m;
        decimal grandTotalCredited = 0m;

        Console.WriteLine();
        Console.WriteLine("==============================================================");
        Console.WriteLine("                  TOP-UP TRANSACTION REPORT");
        Console.WriteLine("==============================================================");

        Console.WriteLine(
            $"{ "Customer",-20}" +
            $"{ "Network",-17}" +
            $"{ "Amount",12}" +
            $"{ "Bonus",12}" +
            $"{ "Extra",10}" +
            $"{ "Credited",12}");

        Console.WriteLine(new string('-', 83));

        foreach (TopUp topUp in topUps)
        {
            string customerName = topUp.CustomerName.Length > 20
                ? topUp.CustomerName[..20]
                : topUp.CustomerName;

            string network = topUp.Network.Length > 17
                ? topUp.Network[..17]
                : topUp.Network;

            Console.WriteLine(
                $"{customerName,-20}" +
                $"{network,-17}" +
                $"{topUp.Amount.ToString("N2", CultureInfo.InvariantCulture),12}" +
                $"{topUp.PercentageBonus.ToString("N2", CultureInfo.InvariantCulture),12}" +
                $"{topUp.ExtraBonus.ToString("N2", CultureInfo.InvariantCulture),10}" +
                $"{topUp.TotalCredited.ToString("N2", CultureInfo.InvariantCulture),12}");

            grandTotalAmount += topUp.Amount;
            grandTotalBonus += topUp.PercentageBonus;
            grandTotalExtra += topUp.ExtraBonus;
            grandTotalCredited += topUp.TotalCredited;
        }

        Console.WriteLine(new string('-', 83));

        Console.WriteLine(
            $"{ "GRAND TOTAL",-37}" +
            $"{grandTotalAmount.ToString("N2", CultureInfo.InvariantCulture),12}" +
            $"{grandTotalBonus.ToString("N2", CultureInfo.InvariantCulture),12}" +
            $"{grandTotalExtra.ToString("N2", CultureInfo.InvariantCulture),10}" +
            $"{grandTotalCredited.ToString("N2", CultureInfo.InvariantCulture),12}");

        Console.WriteLine("==============================================================");
        Console.WriteLine("All five top-ups processed successfully.");
    }
}
