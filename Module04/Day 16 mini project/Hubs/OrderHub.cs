using Day16MiniProject.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Day16MiniProject.Hubs;

[Authorize]
public sealed class OrderHub(
    IOrderReadService orderReadService,
    IAuthorizationService authorizationService) : Hub
{
    public static string GroupNameFor(int orderId) => $"orders:{orderId}";

    public async Task Watch(int orderId)
    {
        if (Context.User?.Identity?.IsAuthenticated != true)
        {
            throw new HubException("Authentication is required.");
        }

        var order = await orderReadService.GetOrderAsync(orderId, Context.ConnectionAborted);
        if (order is null)
        {
            throw new HubException("Order cannot be watched.");
        }

        var authResult = await authorizationService.AuthorizeAsync(
            Context.User,
            order,
            new OrderResourceAccessRequirement());

        if (!authResult.Succeeded)
        {
            throw new HubException("You are not authorized to watch this order.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GroupNameFor(orderId),
            Context.ConnectionAborted);
    }

    public Task Unwatch(int orderId)
        => Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            GroupNameFor(orderId),
            Context.ConnectionAborted);
}
