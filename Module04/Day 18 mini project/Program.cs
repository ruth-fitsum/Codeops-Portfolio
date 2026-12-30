using Day18MiniProject.Abstractions;
using Day18MiniProject.Endpoints;
using Day18MiniProject.Queue;
using Day18MiniProject.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(new BoundedWorkQueue<NotificationJob>(capacity: 512));
builder.Services.AddSingleton(new BoundedWorkQueue<ComplaintClassificationJob>(capacity: 512));
builder.Services.AddSingleton<JobTelemetryCounters>();

builder.Services.AddScoped<INotificationDeliveryService, NoOpNotificationDeliveryService>();
builder.Services.AddScoped<IComplaintClassifierService, NoOpComplaintClassifierService>();
builder.Services.AddScoped<IOrphanedFileCleanupService, NoOpOrphanedFileCleanupService>();
builder.Services.AddScoped<IDailyDigestService, NoOpDailyDigestService>();

builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHostedService<ComplaintClassificationWorker>();
builder.Services.AddHostedService<OrphanedFileSweeperHostedService>();
builder.Services.AddHostedService<DailyDigestHostedService>();

var app = builder.Build();
app.MapDeferredWorkEndpoints();
app.Run();

sealed class NoOpNotificationDeliveryService : INotificationDeliveryService
{
    public Task DeliverAsync(NotificationJob job, CancellationToken cancellationToken) => Task.CompletedTask;
}

sealed class NoOpComplaintClassifierService : IComplaintClassifierService
{
    public Task ClassifyAsync(ComplaintClassificationJob job, CancellationToken cancellationToken) => Task.CompletedTask;
}

sealed class NoOpOrphanedFileCleanupService : IOrphanedFileCleanupService
{
    public Task SweepOrphanedFilesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

sealed class NoOpDailyDigestService : IDailyDigestService
{
    public Task GenerateDailyDigestAsync(DateTimeOffset runAtAddisLocal, CancellationToken cancellationToken) => Task.CompletedTask;
}
