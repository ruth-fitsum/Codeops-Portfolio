using System.Security.Claims;
using Day16SignalrOrders.Events;
using Day16SignalrOrders.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<IOrderReadService, DemoOrderReadService>();
builder.Services.AddSingleton<OrderStatusChangedHandler>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                // Scoped strictly to /hubs so bearer tokens are not accepted via query string on REST routes
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Unauthenticated requests to /hubs/orders are refused (401 Unauthorized)
app.MapHub<OrderHub>("/hubs/orders").RequireAuthorization();

app.Run();

sealed class DemoOrderReadService : IOrderReadService
{
    private static readonly Dictionary<int, string> OrderOwners = new()
    {
        [1001] = "customer-1",
        [1002] = "customer-2"
    };

    public Task<bool> CanUserWatchOrderAsync(int orderId, ClaimsPrincipal user, CancellationToken ct = default)
    {
        if (!OrderOwners.TryGetValue(orderId, out var ownerId))
        {
            return Task.FromResult(false);
        }

        if (user.IsInRole("Admin"))
        {
            return Task.FromResult(true);
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Task.FromResult(string.Equals(userId, ownerId, StringComparison.Ordinal));
    }
}
