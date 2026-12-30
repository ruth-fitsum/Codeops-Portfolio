using System.Threading.Channels;
using Day15MiniProject.Abstractions;
using Day15MiniProject.Templates;

namespace Day15MiniProject.Events;

public sealed record OrderPlacedEvent(
    Guid OrderId,
    string OrderCode,
    string RecipientId,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    decimal TotalEtb,
    string DeliveryArea,
    DateTimeOffset PlacedOnUtc,
    string IdempotencyKey
);

public sealed record DeliveryConfirmationUploadedEvent(
    Guid DeliveryId,
    string DeliveryCode,
    string RecipientId,
    string RecipientName,
    string RecipientEmail,
    string RecipientPhone,
    string DeliveryArea,
    DateTimeOffset UploadedAtUtc,
    string IdempotencyKey
);

public sealed record MenuPhotoUpdatedEvent(
    Guid MenuItemId,
    string MenuItemCode,
    string MenuItemTitle,
    string SubscriberId,
    string SubscriberEmail,
    string SubscriberPhone,
    DateTimeOffset UpdatedAtUtc,
    string IdempotencyKey
);

public interface INotificationQueue
{
    ValueTask EnqueueAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default);
}

public sealed class ChannelNotificationQueue : INotificationQueue
{
    private readonly Channel<NotificationDispatchRequest> _channel =
        System.Threading.Channels.Channel.CreateUnbounded<NotificationDispatchRequest>();

    public ChannelReader<NotificationDispatchRequest> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(request, cancellationToken);
}

// Application/domain service raises events without knowing email/SMS internals or waiting on sends.
public sealed class NotificationEventService(INotificationQueue queue)
{
    public ValueTask RaiseOrderPlacedAsync(OrderPlacedEvent evt, CancellationToken ct = default)
    {
        var t = NotificationTemplates.OrderPlaced(
            evt.OrderCode, evt.CustomerName, evt.TotalEtb, evt.DeliveryArea, evt.PlacedOnUtc);

        return queue.EnqueueAsync(new NotificationDispatchRequest(
            EventName: nameof(OrderPlacedEvent),
            RecipientId: evt.RecipientId,
            EmailAddress: evt.CustomerEmail,
            PhoneNumber: evt.CustomerPhone,
            Subject: t.Subject,
            HtmlBody: t.Html,
            PlainTextBody: t.PlainText,
            SmsBody: t.Sms,
            IsTransactional: true,
            IdempotencyKey: evt.IdempotencyKey,
            OccurredAtUtc: evt.PlacedOnUtc
        ), ct);
    }

    public ValueTask RaiseDeliveryConfirmationUploadedAsync(
        DeliveryConfirmationUploadedEvent evt, CancellationToken ct = default)
    {
        var t = NotificationTemplates.DeliveryConfirmationUploaded(
            evt.DeliveryCode, evt.RecipientName, evt.DeliveryArea, evt.UploadedAtUtc);

        return queue.EnqueueAsync(new NotificationDispatchRequest(
            EventName: nameof(DeliveryConfirmationUploadedEvent),
            RecipientId: evt.RecipientId,
            EmailAddress: evt.RecipientEmail,
            PhoneNumber: evt.RecipientPhone,
            Subject: t.Subject,
            HtmlBody: t.Html,
            PlainTextBody: t.PlainText,
            SmsBody: t.Sms,
            IsTransactional: true,
            IdempotencyKey: evt.IdempotencyKey,
            OccurredAtUtc: evt.UploadedAtUtc
        ), ct);
    }

    public ValueTask RaiseMenuPhotoUpdatedAsync(MenuPhotoUpdatedEvent evt, CancellationToken ct = default)
    {
        var t = NotificationTemplates.MenuPhotoUpdated(
            evt.MenuItemCode, evt.MenuItemTitle, evt.UpdatedAtUtc);

        return queue.EnqueueAsync(new NotificationDispatchRequest(
            EventName: nameof(MenuPhotoUpdatedEvent),
            RecipientId: evt.SubscriberId,
            EmailAddress: evt.SubscriberEmail,
            PhoneNumber: evt.SubscriberPhone,
            Subject: t.Subject,
            HtmlBody: t.Html,
            PlainTextBody: t.PlainText,
            SmsBody: t.Sms,
            IsTransactional: false,
            IdempotencyKey: evt.IdempotencyKey,
            OccurredAtUtc: evt.UpdatedAtUtc
        ), ct);
    }
}
