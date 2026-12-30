using Day18MiniProject.Abstractions;
using Day18MiniProject.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Day18MiniProject.Endpoints;

public sealed record OrderCheckoutRequest(
    string OrderCode,
    string CustomerEmail,
    string CustomerPhone
);

public static class DeferredWorkEndpoints
{
    public static void MapDeferredWorkEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/orders/checkout", async (
            OrderCheckoutRequest req,
            BoundedWorkQueue<NotificationJob> notificationQueue) =>
        {
            // Never pass the HTTP request CancellationToken into enqueued background jobs
            // so client disconnects or request completion do not cancel deferred sends.
            var emailJob = new NotificationJob(
                JobId: Guid.NewGuid().ToString("N"),
                Channel: DeliveryChannel.Email,
                Recipient: req.CustomerEmail,
                SubjectOrSummary: $"Order {req.OrderCode} Confirmed",
                Body: $"Confirmed order {req.OrderCode}.",
                IdempotencyKey: $"order-{req.OrderCode}-email"
            );

            var smsJob = new NotificationJob(
                JobId: Guid.NewGuid().ToString("N"),
                Channel: DeliveryChannel.Sms,
                Recipient: req.CustomerPhone,
                SubjectOrSummary: $"Order {req.OrderCode}",
                Body: $"Order {req.OrderCode} confirmed.",
                IdempotencyKey: $"order-{req.OrderCode}-sms"
            );

            await notificationQueue.EnqueueAsync(emailJob, CancellationToken.None);
            await notificationQueue.EnqueueAsync(smsJob, CancellationToken.None);

            return Results.Accepted($"/api/v1/orders/{req.OrderCode}", new
            {
                req.OrderCode,
                queuedChannels = new[] { "Email", "Sms" }
            });
        });
    }
}
