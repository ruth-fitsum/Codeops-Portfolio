using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Day18BackgroundWorkers.Background;

public sealed record EmailJob(string To, string Subject, string Body, string IdempotencyKey);

public sealed interface IScopedOrderWorkRunner
{
    Task ProcessEmailJobAsync(EmailJob job, CancellationToken cancellationToken);
}

public sealed class BoundedJobQueue<T>
{
    private readonly Channel<T> _channel;

    public BoundedJobQueue(int capacity = 256)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        };
        _channel = Channel.CreateBounded<T>(options);
    }

    public ChannelReader<T> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(T item, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(item, cancellationToken);
}

// Resolves scoped services one scope per job via IServiceScopeFactory.
public sealed class NotificationWorker(
    BoundedJobQueue<EmailJob> queue,
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IScopedOrderWorkRunner>();
            try
            {
                await runner.ProcessEmailJobAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed processing email job {Key}", job.IdempotencyKey);
            }
        }
    }
}

// Hourly orphaned-file sweeper passing stoppingToken to Task.Delay so shutdown is immediate.
public sealed class OrphanedFileSweeperWorker(
    ILogger<OrphanedFileSweeperWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                logger.LogInformation("Running hourly orphaned-file sweep.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Orphaned-file sweeper stopping immediately on host shutdown.");
                break;
            }
        }
    }
}
