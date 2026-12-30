using System.Net;
using System.Text;
using Day15MiniProject.Abstractions;

namespace Day15MiniProject.Channels;

public sealed class FileEmailSender(string outboxDirectory) : IEmailSender
{
    private readonly string _outboxPath = Path.GetFullPath(outboxDirectory);

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_outboxPath);
        var safeFileKey = string.Concat(message.IdempotencyKey.Where(char.IsLetterOrDigit));
        if (string.IsNullOrWhiteSpace(safeFileKey))
        {
            safeFileKey = Guid.NewGuid().ToString("N");
        }

        var path = Path.Combine(_outboxPath, $"{safeFileKey}.eml");
        var boundary = $"=_Part_{Guid.NewGuid():N}";

        var eml = new StringBuilder()
            .AppendLine($"To: {message.To}")
            .AppendLine($"Subject: {message.Subject}")
            .AppendLine($"X-Idempotency-Key: {message.IdempotencyKey}")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine($"Content-Type: multipart/alternative; boundary="{boundary}"")
            .AppendLine()
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .AppendLine(message.PlainTextBody)
            .AppendLine()
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/html; charset=utf-8")
            .AppendLine()
            .AppendLine(message.HtmlBody)
            .AppendLine()
            .AppendLine($"--{boundary}--")
            .ToString();

        await File.WriteAllTextAsync(path, eml, Encoding.UTF8, cancellationToken);
    }
}

public sealed class EmailNotificationChannel(IEmailSender emailSender) : INotificationChannel
{
    public NotificationChannelKind Channel => NotificationChannelKind.Email;

    public Task SendAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default)
    {
        var email = new EmailMessage(
            To: request.EmailAddress,
            Subject: request.Subject,
            HtmlBody: request.HtmlBody,
            PlainTextBody: request.PlainTextBody,
            IdempotencyKey: $"{request.IdempotencyKey}:email"
        );

        return emailSender.SendAsync(email, cancellationToken);
    }
}

public sealed class FileSmsSender(string outboxDirectory)
{
    private readonly string _outboxPath = Path.GetFullPath(outboxDirectory);

    public async Task WriteSmsAsync(string toPhone, string idempotencyKey, string body, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_outboxPath);
        var safeKey = string.Concat(idempotencyKey.Where(char.IsLetterOrDigit));
        var path = Path.Combine(_outboxPath, $"{safeKey}.sms.txt");
        var content = $"To: {toPhone}{Environment.NewLine}Idempotency-Key: {idempotencyKey}{Environment.NewLine}Body: {body}{Environment.NewLine}";
        await File.WriteAllTextAsync(path, content, Encoding.UTF8, ct);
    }
}

public sealed class SmsNotificationChannel(FileSmsSender smsSender) : INotificationChannel
{
    public NotificationChannelKind Channel => NotificationChannelKind.Sms;

    public Task SendAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default)
        => smsSender.WriteSmsAsync(
            request.PhoneNumber,
            $"{request.IdempotencyKey}:sms",
            request.SmsBody,
            cancellationToken);
}

public static class HtmlSafeText
{
    public static string Encode(string value) => WebUtility.HtmlEncode(value);
}
