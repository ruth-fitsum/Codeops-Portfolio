namespace Day18MiniProject.Abstractions;

public enum DeliveryChannel
{
    Email,
    Sms
}

public sealed record NotificationJob(
    string JobId,
    DeliveryChannel Channel,
    string Recipient,
    string SubjectOrSummary,
    string Body,
    string IdempotencyKey
);

public sealed record ComplaintClassificationJob(
    Guid ComplaintId,
    string SanitizedText
);

public interface INotificationDeliveryService
{
    Task DeliverAsync(NotificationJob job, CancellationToken cancellationToken);
}

public interface IComplaintClassifierService
{
    Task ClassifyAsync(ComplaintClassificationJob job, CancellationToken cancellationToken);
}

public interface IOrphanedFileCleanupService
{
    Task SweepOrphanedFilesAsync(CancellationToken cancellationToken);
}

public interface IDailyDigestService
{
    Task GenerateDailyDigestAsync(DateTimeOffset runAtAddisLocal, CancellationToken cancellationToken);
}
