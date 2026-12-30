using System.Collections.Concurrent;
using Day18MiniProject.Abstractions;
using Day18MiniProject.Queue;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Day18MiniProject.Workers;

public sealed class JobTelemetryCounters
{
    private long _processedJobs;
    private long _failedJobs;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastRunByJob = new();

    public long ProcessedJobs => Interlocked.Read(ref _processedJobs);
    public long FailedJobs => Interlocked.Read(ref _failedJobs);
    public IReadOnlyDictionary<string, DateTimeOffset> LastRunByJob => _lastRunByJob;

    public void RecordSuccess(string jobName, DateTimeOffset timestamp)
    {
        Interlocked.Increment(ref _processedJobs);
        _lastRunByJob[jobName] = timestamp;
    }

    public void RecordFailure(string jobName, DateTimeOffset timestamp)
    {
        Interlocked.Increment(ref _failedJobs);
        _lastRunByJob[jobName] = timestamp;
    }
}

// Handles both email and SMS jobs off the request path, creating one DI scope per job.
public sealed class NotificationWorker(
    BoundedWorkQueue<NotificationJob> notificationQueue,
    IServiceScopeFactory scopeFactory,
    JobTelemetryCounters telemetry,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in notificationQueue.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var deliveryService = scope.ServiceProvider.GetRequiredService<INotificationDeliveryService>();
            try
            {
                await deliveryService.DeliverAsync(job, stoppingToken);
                telemetry.RecordSuccess($"Notification:{job.Channel}", DateTimeOffset.UtcNow);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                telemetry.RecordFailure($"Notification:{job.Channel}", DateTimeOffset.UtcNow);
                logger.LogError(ex, "Failed to process {Channel} job {JobId}", job.Channel, job.JobId);
            }
        }
    }
}

public sealed class ComplaintClassificationWorker(
    BoundedWorkQueue<ComplaintClassificationJob> complaintQueue,
    IServiceScopeFactory scopeFactory,
    JobTelemetryCounters telemetry,
    ILogger<ComplaintClassificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in complaintQueue.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var classifier = scope.ServiceProvider.GetRequiredService<IComplaintClassifierService>();
            try
            {
                await classifier.ClassifyAsync(job, stoppingToken);
                telemetry.RecordSuccess("ComplaintClassification", DateTimeOffset.UtcNow);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                telemetry.RecordFailure("ComplaintClassification", DateTimeOffset.UtcNow);
                logger.LogError(ex, "Failed to classify complaint {ComplaintId}", job.ComplaintId);
            }
        }
    }
}

public sealed class OrphanedFileSweeperHostedService(
    IServiceScopeFactory scopeFactory,
    JobTelemetryCounters telemetry,
    ILogger<OrphanedFileSweeperHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(SweepInterval, stoppingToken);

                using var scope = scopeFactory.CreateScope();
                var cleanup = scope.ServiceProvider.GetRequiredService<IOrphanedFileCleanupService>();
                await cleanup.SweepOrphanedFilesAsync(stoppingToken);
                telemetry.RecordSuccess("OrphanedFileSweeper", DateTimeOffset.UtcNow);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                telemetry.RecordFailure("OrphanedFileSweeper", DateTimeOffset.UtcNow);
                logger.LogError(ex, "Orphaned file sweep failed.");
            }
        }
    }
}

public sealed class DailyDigestHostedService(
    IServiceScopeFactory scopeFactory,
    JobTelemetryCounters telemetry,
    ILogger<DailyDigestHostedService> logger) : BackgroundService
{
    private static readonly TimeZoneInfo AddisTimeZone = ResolveAddisTimeZone();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var (nextAddisRun, delay) = ComputeNext2100AddisDelay(DateTimeOffset.UtcNow);
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, stoppingToken);
                }

                using var scope = scopeFactory.CreateScope();
                var digestService = scope.ServiceProvider.GetRequiredService<IDailyDigestService>();
                await digestService.GenerateDailyDigestAsync(nextAddisRun, stoppingToken);
                telemetry.RecordSuccess("DailyDigest2100EAT", DateTimeOffset.UtcNow);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                telemetry.RecordFailure("DailyDigest2100EAT", DateTimeOffset.UtcNow);
                logger.LogError(ex, "Daily 21:00 Addis digest job failed.");
            }
        }
    }

    public static (DateTimeOffset NextAddisRun, TimeSpan Delay) ComputeNext2100AddisDelay(DateTimeOffset utcNow)
    {
        var addisNow = TimeZoneInfo.ConvertTime(utcNow, AddisTimeZone);
        var today2100 = new DateTime(addisNow.Year, addisNow.Month, addisNow.Day, 21, 0, 0, DateTimeKind.Unspecified);
        var nextLocal = addisNow.DateTime < today2100 ? today2100 : today2100.AddDays(1);
        var offset = AddisTimeZone.GetUtcOffset(nextLocal);
        var nextAddisOffset = new DateTimeOffset(nextLocal, offset);
        var delay = nextAddisOffset - utcNow;
        return (nextAddisOffset, delay < TimeSpan.Zero ? TimeSpan.Zero : delay);
    }

    private static TimeZoneInfo ResolveAddisTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone(
                "Africa/Addis_Ababa", TimeSpan.FromHours(3), "East Africa Time", "EAT");
        }
    }
}
