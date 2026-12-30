using System.Globalization;

namespace AddisEats.Exercises;

internal class Program
{
    // Replace this with your own name before submitting.
    private const string StudentName = "Your Name";

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        PrintIntroduction();
        PrintPrimitiveTypes();
        PrintReceipt();
        DemonstrateIntegerDivision();
        DemonstrateAssignmentAndLists();
        DemonstrateNullableStrings();
        ValidateEtbAmount();
    }

    private static void PrintIntroduction()
    {
        Console.WriteLine(StudentName);
        Console.WriteLine(DateTime.Now.ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
        Console.WriteLine("CodeOps Module 4 — .NET track");
        Console.WriteLine();
    }

    private static void PrintPrimitiveTypes()
    {
        Console.WriteLine("=== Primitive types ===");

        bool isOrderPaid = false;
        byte itemCount = 3;
        sbyte tableNumber = 12;
        short preparationMinutes = 25;
        ushort dailyOrderLimit = 500;
        int orderId = 1042;
        uint customerId = 2500U;
        long totalOrdersThisYear = 125000L;
        ulong lifetimeBirrProcessed = 9000000UL;
        char deliveryZone = 'B';
        float foodRating = 4.7F;
        double distanceKm = 6.35;
        decimal orderTotal = 1540.50m;

        Console.WriteLine($"Boolean: {isOrderPaid}");
        Console.WriteLine($"Byte: {itemCount}");
        Console.WriteLine($"SByte: {tableNumber}");
        Console.WriteLine($"Int16: {preparationMinutes}");
        Console.WriteLine($"UInt16: {dailyOrderLimit}");
        Console.WriteLine($"Int32: {orderId}");
        Console.WriteLine($"UInt32: {customerId}");
        Console.WriteLine($"Int64: {totalOrdersThisYear}");
        Console.WriteLine($"UInt64: {lifetimeBirrProcessed}");
        Console.WriteLine($"Char: {deliveryZone}");
        Console.WriteLine($"Single: {foodRating}");
        Console.WriteLine($"Double: {distanceKm}");
        Console.WriteLine($"Decimal: {orderTotal}");
        Console.WriteLine();
    }

    private static void PrintReceipt()
    {
        decimal subtotal = 1480.5m;
        decimal deliveryFee = 60m;
        decimal total = subtotal + deliveryFee;

        Console.WriteLine("=== Addis Eats receipt ===");
        Console.WriteLine($"Subtotal: {subtotal,10:N2}");
        Console.WriteLine($"Delivery: {deliveryFee,10:N2}");
        Console.WriteLine($"Total:    {total,10:N2}");
        Console.WriteLine();
    }

    private static void DemonstrateIntegerDivision()
    {
        int integerResult = 7 / 2;
        decimal decimalResult = (decimal)7 / 2;

        Console.WriteLine("=== Integer division ===");
        Console.WriteLine($"7 / 2 as int: {integerResult}");
        Console.WriteLine($"7 / 2 as decimal: {decimalResult}");
        // Use decimal when splitting a delivery fee three ways so fractional birr is preserved.
        Console.WriteLine();
    }

    private static void DemonstrateAssignmentAndLists()
    {
        // Assigning an int copies its value, so changing the copy does not change the original.
        int originalQuantity = 2;
        int copiedQuantity = originalQuantity;
        copiedQuantity = 5;

        Console.WriteLine("=== Value type assignment ===");
        Console.WriteLine($"Original quantity: {originalQuantity}");
        Console.WriteLine($"Copied quantity: {copiedQuantity}");

        // Assigning a List copies the reference, so both variables point to the same list.
        List<string> originalItems = new() { "Doro wat", "Injera" };
        List<string> copiedItems = originalItems;
        copiedItems.Add("Shiro");

        Console.WriteLine("=== Reference type assignment ===");
        Console.WriteLine($"Original items: {string.Join(", ", originalItems)}");
        Console.WriteLine($"Copied items: {string.Join(", ", copiedItems)}");
        Console.WriteLine();
    }

    private static void DemonstrateNullableStrings()
    {
        string? deliveryNote = null;

        Console.WriteLine("=== Nullable string ===");

        // 1. Explicit null check
        if (deliveryNote is not null)
            Console.WriteLine($"Explicit check length: {deliveryNote.Length}");
        else
            Console.WriteLine("Explicit check length: 0 (value is null)");

        // 2. Null-coalescing operator
        Console.WriteLine($"Null-coalescing length: {(deliveryNote ?? string.Empty).Length}");

        // 3. Null-conditional operator
        Console.WriteLine($"Null-conditional length: {deliveryNote?.Length}");
        Console.WriteLine();
    }

    private static void ValidateEtbAmount()
    {
        Console.Write("Enter an ETB amount: ");
        string? input = Console.ReadLine();

        bool parsed = decimal.TryParse(
            input,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out decimal amount);

        if (!parsed || amount <= 0)
        {
            Console.WriteLine("Invalid amount. Enter a number greater than zero.");
            return;
        }

        Console.WriteLine($"Amount: ETB {amount:N2}");
    }
}
