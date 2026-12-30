using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Day20MiniProject.Hubs;

[Authorize]
public sealed class OrderHub : Hub
{
    public static string GroupFor(int orderId) => $"orders:{orderId}";

    public async Task Watch(int orderId)
    {
        if (Context.User?.Identity?.IsAuthenticated != true)
        {
            throw new HubException("Authentication required.");
        }

        if (orderId <= 0)
        {
            throw new HubException("Invalid order identifier.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(orderId), Context.ConnectionAborted);
    }
}
