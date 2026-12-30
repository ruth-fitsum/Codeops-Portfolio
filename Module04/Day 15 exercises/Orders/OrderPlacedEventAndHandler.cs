using Day15Notifications.Notifications;

namespace Day15Notifications.Orders;

public sealed record OrderPlacedEvent(
    Guid OrderId,
    string OrderNumber,
    string CustomerName,
    string CustomerEmail,
    decimal TotalEtb,
    DateTimeOffset PlacedOnUtc,
    string IdempotencyKey
);

public interface IOrderEventPublisher
{
    Task PublishAsync(OrderPlacedEvent orderPlacedEvent, CancellationToken cancellationToken = default);
}

// OrderService has zero email dependencies or references.
public sealed class OrderService(IOrderEventPublisher eventPublisher)
{
    public async Task<OrderPlacedEvent> PlaceOrderAsync(
        string orderNumber,
        string customerName,
        string customerEmail,
        decimal totalEtb,
        DateTimeOffset placedOnUtc,
        CancellationToken cancellationToken = default)
    {
        var orderId = Guid.NewGuid();
        var evt = new OrderPlacedEvent(
            OrderId: orderId,
            OrderNumber: orderNumber,
            CustomerName: customerName,
            CustomerEmail: customerEmail,
            TotalEtb: totalEtb,
            PlacedOnUtc: placedOnUtc,
            IdempotencyKey: $"order-placed-{orderId:N}"
        );

        await eventPublisher.PublishAsync(evt, cancellationToken);
        return evt;
    }
}

public sealed class OrderPlacedEmailHandler(IEmailSender emailSender)
{
    public async Task HandleAsync(OrderPlacedEvent evt, CancellationToken cancellationToken = default)
    {
        var model = new OrderConfirmedModel(
            OrderNumber: evt.OrderNumber,
            CustomerName: evt.CustomerName,
            CustomerEmail: evt.CustomerEmail,
            TotalEtb: evt.TotalEtb,
            PlacedOnUtc: evt.PlacedOnUtc
        );

        var rendered = OrderConfirmedTemplate.Render(model);
        var message = new EmailMessage(
            To: evt.CustomerEmail,
            Subject: $"Order Confirmed: {evt.OrderNumber}",
            HtmlBody: rendered.HtmlBody,
            PlainTextBody: rendered.PlainTextBody,
            IdempotencyKey: evt.IdempotencyKey
        );

        await emailSender.SendAsync(message, cancellationToken);
    }
}
