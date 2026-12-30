using Day16MiniProject.Contracts;
using Day16MiniProject.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Day16MiniProject.Events;

public sealed record OrderStatusChangedEvent(
    int OrderId,
    string PreviousStatus,
    string CurrentStatus,
    DateTimeOffset ChangedAtUtc
);

public sealed class OrderStatusChangedHandler(IHubContext<OrderHub> hubContext)
{
    public Task HandleAsync(OrderStatusChangedEvent evt, CancellationToken cancellationToken = default)
    {
        var dto = new OrderStatusChangeDto(
            OrderId: evt.OrderId,
            PreviousStatus: evt.PreviousStatus,
            CurrentStatus: evt.CurrentStatus,
            ChangedAtUtc: evt.ChangedAtUtc
        );

        return hubContext.Clients
            .Group(OrderHub.GroupNameFor(evt.OrderId))
            .SendAsync("OrderStatusChanged", dto, cancellationToken);
    }
}
