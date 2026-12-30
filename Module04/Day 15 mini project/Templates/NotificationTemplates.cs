using Day15MiniProject.Channels;

namespace Day15MiniProject.Templates;

public static class AddisTimeFormatter
{
    public static TimeZoneInfo GetAddisTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone(
                "Africa/Addis_Ababa",
                TimeSpan.FromHours(3),
                "East Africa Time",
                "EAT");
        }
    }

    public static string FormatAddisLocal(DateTimeOffset utcTimestamp)
    {
        var addis = TimeZoneInfo.ConvertTime(utcTimestamp, GetAddisTimeZone());
        return $"{addis:yyyy-MM-dd HH:mm} EAT";
    }

    public static string FormatEtb(decimal amount) => $"{amount:0.00} ETB";
}

public static class NotificationTemplates
{
    // Subject lines intentionally exclude recipient names, amounts, and delivery areas.
    public static (string Subject, string Html, string PlainText, string Sms) OrderPlaced(
        string orderCode,
        string customerName,
        decimal totalEtb,
        string deliveryArea,
        DateTimeOffset placedOnUtc)
    {
        var totalFormatted = AddisTimeFormatter.FormatEtb(totalEtb);
        var placedAddis = AddisTimeFormatter.FormatAddisLocal(placedOnUtc);

        var subject = "Order Confirmation";

        var plainText =
            $"Order Confirmation - Reference {orderCode}
" +
            $"Customer: {customerName}
" +
            $"Total: {totalFormatted}
" +
            $"Delivery Area: {deliveryArea}
" +
            $"Placed On: {placedAddis}";

        var html =
            "<html><body>" +
            $"<h1>Order Confirmation - Reference {HtmlSafeText.Encode(orderCode)}</h1>" +
            $"<p>Customer: {HtmlSafeText.Encode(customerName)}</p>" +
            $"<p>Total: {HtmlSafeText.Encode(totalFormatted)}</p>" +
            $"<p>Delivery Area: {HtmlSafeText.Encode(deliveryArea)}</p>" +
            $"<p>Placed On: {HtmlSafeText.Encode(placedAddis)}</p>" +
            "</body></html>";

        var sms = $"Order {orderCode} confirmed. Total: {totalFormatted}. Placed: {placedAddis}.";
        return (subject, html, plainText, sms);
    }

    public static (string Subject, string Html, string PlainText, string Sms) DeliveryConfirmationUploaded(
        string deliveryCode,
        string recipientName,
        string deliveryArea,
        DateTimeOffset uploadedAtUtc)
    {
        var uploadedAddis = AddisTimeFormatter.FormatAddisLocal(uploadedAtUtc);
        var subject = "Delivery Confirmation Update";

        var plainText =
            $"Delivery Confirmation Update - Reference {deliveryCode}
" +
            $"Recipient: {recipientName}
" +
            $"Delivery Area: {deliveryArea}
" +
            $"Confirmed On: {uploadedAddis}";

        var html =
            "<html><body>" +
            $"<h1>Delivery Confirmation Update - Reference {HtmlSafeText.Encode(deliveryCode)}</h1>" +
            $"<p>Recipient: {HtmlSafeText.Encode(recipientName)}</p>" +
            $"<p>Delivery Area: {HtmlSafeText.Encode(deliveryArea)}</p>" +
            $"<p>Confirmed On: {HtmlSafeText.Encode(uploadedAddis)}</p>" +
            "</body></html>";

        var sms = $"Delivery {deliveryCode} confirmation recorded at {uploadedAddis}.";
        return (subject, html, plainText, sms);
    }

    public static (string Subject, string Html, string PlainText, string Sms) MenuPhotoUpdated(
        string menuItemCode,
        string menuItemTitle,
        DateTimeOffset updatedAtUtc)
    {
        var updatedAddis = AddisTimeFormatter.FormatAddisLocal(updatedAtUtc);
        var subject = "Menu Catalog Update";

        var plainText =
            $"Menu Catalog Update - Item {menuItemCode}
" +
            $"Item Title: {menuItemTitle}
" +
            $"Updated On: {updatedAddis}";

        var html =
            "<html><body>" +
            $"<h1>Menu Catalog Update - Item {HtmlSafeText.Encode(menuItemCode)}</h1>" +
            $"<p>Item Title: {HtmlSafeText.Encode(menuItemTitle)}</p>" +
            $"<p>Updated On: {HtmlSafeText.Encode(updatedAddis)}</p>" +
            "</body></html>";

        var sms = $"Menu item {menuItemCode} photo updated at {updatedAddis}.";
        return (subject, html, plainText, sms);
    }
}
