using System.Diagnostics;
using Day18BackgroundWorkers.Background;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Day18BackgroundWorkers.Orders;

public sealed record CreateOrderDto(string CustomerEmail, string OrderCode);

public sealed class RequestCounter
{
    private int _unsafeCount;
    private int _safeCount;

    public int UnsafeCount => _unsafeCount;
    public int SafeCount => _safeCount;

    public void IncrementUnsafe()
    {
        // Non-atomic read-modify-write under high concurrency
        _unsafeCount++;
    }

    public void IncrementSafe()
    {
        // Thread-safe atomic increment
        Interlocked.Increment(ref _safeCount);
    }
}

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/orders", async (
            CreateOrderDto dto,
            BoundedJobQueue<EmailJob> emailQueue,
            RequestCounter counter) =>
        {
            counter.IncrementSafe();
            var sw = Stopwatch.StartNew();

            // Fixed (Exercise 8): do NOT pass the HTTP request CancellationToken into the background enqueue
            // when the job must outlive the HTTP request; use CancellationToken.None so client disconnect
            // does not abort queuing the order email.
            var job = new EmailJob(
                To: dto.CustomerEmail,
                Subject: $"Order {dto.OrderCode} Confirmed",
                Body: $"Your order {dto.OrderCode} has been received.",
                IdempotencyKey: $"order-{dto.OrderCode}"
            );

            await emailQueue.EnqueueAsync(job, CancellationToken.None);
            sw.Stop();

            return Results.Created($"/api/v1/orders/{dto.OrderCode}", new
            {
                dto.OrderCode,
                queuedInMs = sw.Elapsed.TotalMilliseconds
            });
        });
    }
}
