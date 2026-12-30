using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Day16SignalrOrders.Hubs;

public interface IOrderReadService
{
    Task<bool> CanUserWatchOrderAsync(int orderId, ClaimsPrincipal user, CancellationToken ct = default);
}

public sealed record OrderStatusDto(
    int OrderId,
    string Status,
    DateTimeOffset UpdatedAtUtc
);

[Authorize]
public sealed class OrderHub(IOrderReadService orderReadService) : Hub
{
    public static string GroupNameFor(int orderId) => $"order:{orderId}";

    public async Task Watch(int orderId)
    {
        var user = Context.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new HubException("Authentication is required to watch orders.");
        }

        var allowed = await orderReadService.CanUserWatchOrderAsync(orderId, user, Context.ConnectionAborted);
        if (!allowed)
        {
            // Before adding the authorization check, any authenticated user could join any order group.
            // With the authorization check in place, unauthorized callers are rejected with HubException / 403-style denial.
            throw new HubException("You are not authorized to watch this order.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupNameFor(orderId), Context.ConnectionAborted);
    }

    public Task Unwatch(int orderId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupNameFor(orderId), Context.ConnectionAborted);
}
