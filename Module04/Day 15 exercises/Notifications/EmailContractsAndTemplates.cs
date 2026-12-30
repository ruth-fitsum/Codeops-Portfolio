using System.Net;
using System.Text;

namespace Day15Notifications.Notifications;

public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    string IdempotencyKey
)
{
    public string To { get; init; } = !string.IsNullOrWhiteSpace(To)
        ? To
        : throw new ArgumentException("Recipient is required.", nameof(To));

    public string Subject { get; init; } = !string.IsNullOrWhiteSpace(Subject)
        ? Subject
        : throw new ArgumentException("Subject is required.", nameof(Subject));

    public string HtmlBody { get; init; } = !string.IsNullOrWhiteSpace(HtmlBody)
        ? HtmlBody
        : throw new ArgumentException("HTML body is required.", nameof(HtmlBody));

    public string PlainTextBody { get; init; } = !string.IsNullOrWhiteSpace(PlainTextBody)
        ? PlainTextBody
        : throw new ArgumentException("Plain text body is required.", nameof(PlainTextBody));
}

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed class FileEmailSender : IEmailSender
{
    private readonly string _outboxDirectory;

    public FileEmailSender(string outboxDirectory)
    {
        _outboxDirectory = Path.GetFullPath(outboxDirectory);
        Directory.CreateDirectory(_outboxDirectory);
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var safeKey = string.Concat(message.IdempotencyKey.Where(char.IsLetterOrDigit));
        if (string.IsNullOrEmpty(safeKey)) safeKey = Guid.NewGuid().ToString("N");

        var filePath = Path.Combine(_outboxDirectory, $"{safeKey}.eml");
        var boundary = $"=_Part_{Guid.NewGuid():N}";

        var eml = new StringBuilder();
        eml.AppendLine($"To: {message.To}");
        eml.AppendLine($"Subject: {message.Subject}");
        eml.AppendLine($"X-Idempotency-Key: {message.IdempotencyKey}");
        eml.AppendLine("MIME-Version: 1.0");
        eml.AppendLine($"Content-Type: multipart/alternative; boundary=\"{boundary}\"");
        eml.AppendLine();
        eml.AppendLine($"--{boundary}");
        eml.AppendLine("Content-Type: text/plain; charset=utf-8");
        eml.AppendLine();
        eml.AppendLine(message.PlainTextBody);
        eml.AppendLine();
        eml.AppendLine($"--{boundary}");
        eml.AppendLine("Content-Type: text/html; charset=utf-8");
        eml.AppendLine();
        eml.AppendLine(message.HtmlBody);
        eml.AppendLine();
        eml.AppendLine($"--{boundary}--");

        await File.WriteAllTextAsync(filePath, eml.ToString(), Encoding.UTF8, cancellationToken);
    }
}

public sealed record OrderConfirmedModel(
    string OrderNumber,
    string CustomerName,
    string CustomerEmail,
    decimal TotalEtb,
    DateTimeOffset PlacedOnUtc
);

public static class OrderConfirmedTemplate
{
    private static readonly TimeZoneInfo AddisTz = GetAddisTimeZone();

    public static (string HtmlBody, string PlainTextBody, string FormattedTotal, string FormattedAddisTime) Render(
        OrderConfirmedModel model)
    {
        var safeCustomerName = WebUtility.HtmlEncode(model.CustomerName);
        var safeOrderNumber = WebUtility.HtmlEncode(model.OrderNumber);
        var formattedTotal = $"{model.TotalEtb:0.00} ETB";
        var safeTotal = WebUtility.HtmlEncode(formattedTotal);

        var addisLocal = TimeZoneInfo.ConvertTime(model.PlacedOnUtc, AddisTz);
        var formattedAddisTime = $"{addisLocal:yyyy-MM-dd HH:mm} EAT";
        var safeAddisTime = WebUtility.HtmlEncode(formattedAddisTime);

        var htmlBody = "<html><body>" +
            $"<h1>Order Confirmed - {safeOrderNumber}</h1>" +
            $"<p>Hello {safeCustomerName},</p>" +
            "<p>Your order has been confirmed.</p>" +
            "<ul>" +
            $"<li><strong>Total:</strong> {safeTotal}</li>" +
            $"<li><strong>Placed On (Addis Local Time):</strong> {safeAddisTime}</li>" +
            "</ul>" +
            "</body></html>";

        var plainTextBody =
            $"Order Confirmed - {model.OrderNumber}\n" +
            $"Hello {model.CustomerName},\n" +
            "Your order has been confirmed.\n" +
            $"Total: {formattedTotal}\n" +
            $"Placed On (Addis Local Time): {formattedAddisTime}";

        return (htmlBody, plainTextBody, formattedTotal, formattedAddisTime);
    }

    private static TimeZoneInfo GetAddisTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone(
                "Africa/Addis_Ababa", TimeSpan.FromHours(3), "East Africa Time", "EAT");
        }
    }
}

public sealed class RetryingEmailSender : IEmailSender
{
    private readonly IEmailSender _inner;
    private readonly Func<int, Task<bool>>? _simulateTimeoutAttempt;
    private readonly HashSet<string> _sentKeys = [];
    private readonly int _maxAttempts;
    private readonly TimeSpan _baseDelay;

    public RetryingEmailSender(
        IEmailSender inner,
        int maxAttempts = 4,
        TimeSpan? baseDelay = null,
        Func<int, Task<bool>>? simulateTimeoutAttempt = null)
    {
        _inner = inner;
        _maxAttempts = maxAttempts;
        _baseDelay = baseDelay ?? TimeSpan.FromMilliseconds(100);
        _simulateTimeoutAttempt = simulateTimeoutAttempt;
    }

    public int ProducedMessageCount => _sentKeys.Count;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (_sentKeys.Contains(message.IdempotencyKey))
        {
            return;
        }

        for (int attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            try
            {
                if (_simulateTimeoutAttempt is not null && await _simulateTimeoutAttempt(attempt))
                {
                    throw new TimeoutException($"Simulated timeout on attempt {attempt}.");
                }

                await _inner.SendAsync(message, cancellationToken);
                _sentKeys.Add(message.IdempotencyKey);
                return;
            }
            catch (TimeoutException) when (attempt < _maxAttempts)
            {
                var backoff = TimeSpan.FromMilliseconds(_baseDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
                await Task.Delay(backoff, cancellationToken);
            }
        }

        throw new TimeoutException("Email delivery timed out after retries.");
    }
}
