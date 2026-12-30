namespace Day15MiniProject.Abstractions;

public enum NotificationChannelKind
{
    Email,
    Sms
}

public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    string IdempotencyKey
)
{
    public string To { get; init; } = !string.IsNullOrWhiteSpace(To)
        ? To : throw new ArgumentException("Recipient email is required.", nameof(To));

    public string Subject { get; init; } = !string.IsNullOrWhiteSpace(Subject)
        ? Subject : throw new ArgumentException("Subject is required.", nameof(Subject));

    public string HtmlBody { get; init; } = !string.IsNullOrWhiteSpace(HtmlBody)
        ? HtmlBody : throw new ArgumentException("HTML body is required.", nameof(HtmlBody));

    public string PlainTextBody { get; init; } = !string.IsNullOrWhiteSpace(PlainTextBody)
        ? PlainTextBody : throw new ArgumentException("Plain text body is required.", nameof(PlainTextBody));

    public string IdempotencyKey { get; init; } = !string.IsNullOrWhiteSpace(IdempotencyKey)
        ? IdempotencyKey : throw new ArgumentException("Idempotency key is required.", nameof(IdempotencyKey));
}

public sealed record NotificationDispatchRequest(
    string EventName,
    string RecipientId,
    string EmailAddress,
    string PhoneNumber,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    string SmsBody,
    bool IsTransactional,
    string IdempotencyKey,
    DateTimeOffset OccurredAtUtc
);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public interface INotificationChannel
{
    NotificationChannelKind Channel { get; }
    Task SendAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default);
}

public interface INotificationPreferenceStore
{
    bool IsChannelEnabled(string recipientId, NotificationChannelKind channel);
}

public sealed record DeadLetterEntry(
    string IdempotencyKey,
    string EventName,
    NotificationChannelKind Channel,
    string RecipientId,
    int Attempts,
    string LastError,
    DateTimeOffset FailedAtUtc
);

public interface IDeadLetterStore
{
    Task RecordAsync(DeadLetterEntry entry, CancellationToken cancellationToken = default);
    IReadOnlyList<DeadLetterEntry> Entries { get; }
}
