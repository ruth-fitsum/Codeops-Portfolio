using Day16SignalrOrders.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Day16SignalrOrders.Events;

public sealed record OrderStatusChangedEvent(
    int OrderId,
    string NewStatus,
    DateTimeOffset UpdatedAtUtc
);

public sealed class OrderStatusChangedHandler(IHubContext<OrderHub> hubContext)
{
    public async Task HandleAsync(OrderStatusChangedEvent evt, CancellationToken ct = default)
    {
        var dto = new OrderStatusDto(evt.OrderId, evt.NewStatus, evt.UpdatedAtUtc);
        await hubContext.Clients
            .Group(OrderHub.GroupNameFor(evt.OrderId))
            .SendAsync("OrderStatusChanged", dto, ct);
    }
}
