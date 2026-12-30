using Day16MiniProject.Authorization;
using Day16MiniProject.Contracts;
using Day16MiniProject.Events;
using Day16MiniProject.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();

builder.Services.AddSingleton<IOrderReadService, SeededOrderReadService>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderResourceAuthorizationHandler>();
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

                // Only read bearer tokens from query string on /hubs paths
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

app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders").RequireAuthorization();

app.Run();

sealed class SeededOrderReadService : IOrderReadService
{
    private static readonly Dictionary<int, OrderSummaryRecord> Orders = new()
    {
        [501] = new OrderSummaryRecord(501, "customer-a", "Confirmed", DateTimeOffset.UtcNow),
        [502] = new OrderSummaryRecord(502, "customer-b", "Preparing", DateTimeOffset.UtcNow)
    };

    public Task<OrderSummaryRecord?> GetOrderAsync(int orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Orders.TryGetValue(orderId, out var order) ? order : null);
}
