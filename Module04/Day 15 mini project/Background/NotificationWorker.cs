using Day15MiniProject.Delivery;
using Day15MiniProject.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Day15MiniProject.Background;

public sealed class NotificationWorker(
    ChannelNotificationQueue queue,
    NotificationDispatcher dispatcher,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await dispatcher.DispatchAsync(request, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error processing notification {Key}", request.IdempotencyKey);
            }
        }
    }
}
