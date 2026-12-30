using Day18BackgroundWorkers.Background;
using Day18BackgroundWorkers.Orders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(new BoundedJobQueue<EmailJob>(capacity: 256));
builder.Services.AddSingleton<RequestCounter>();
builder.Services.AddScoped<IScopedOrderWorkRunner, DemoScopedOrderWorkRunner>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHostedService<OrphanedFileSweeperWorker>();

var app = builder.Build();
app.MapOrderEndpoints();
app.Run();

sealed class DemoScopedOrderWorkRunner : IScopedOrderWorkRunner
{
    public Task ProcessEmailJobAsync(EmailJob job, CancellationToken cancellationToken)
        => Task.CompletedTask;
}
