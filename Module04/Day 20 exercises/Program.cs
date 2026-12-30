using System.ComponentModel.DataAnnotations;
using Day20AuditResilience.Health;
using Day20AuditResilience.OrderPipeline;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Exercise 5: ValidateOnBuild + ValidateScopes enabled on container
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Services.AddValidatedOptions<SampleServiceOptions>("Service");

builder.Services.AddSingleton<OrderCreationSummary>();
builder.Services.AddSingleton<IDomainEventHandler<OrderCreatedDomainEvent>, EmailQueuedHandler>();
builder.Services.AddSingleton<IDomainEventHandler<OrderCreatedDomainEvent>, SmsQueuedHandler>();
builder.Services.AddSingleton<IDomainEventHandler<OrderCreatedDomainEvent>, HubStatusPushedHandler>();
builder.Services.AddSingleton<OrderWorkflowCoordinator>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

builder.Services.AddHealthChecks()
    .AddCheck("hard-store", new HardDependencyReadinessCheck(_ => Task.FromResult(true)), tags: ["ready"]);

var app = builder.Build();

// Pipeline ordering: UseCors before UseAuthentication/UseAuthorization so CORS headers/preflight
// are handled consistently before auth challenges.
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapSplitHealthEndpoints();

app.MapPost("/api/v1/orders/drill", async (
    OrderWorkflowCoordinator coordinator,
    CancellationToken ct) =>
{
    var evt = new OrderCreatedDomainEvent(Guid.NewGuid(), "ORD-2001", 950.00m);
    var steps = await coordinator.ExecuteOrderPlacedAsync(evt, ct);
    return Results.Created($"/api/v1/orders/{evt.OrderId}", new { evt.OrderId, stepsCompleted = steps });
});

app.Run();

public sealed class SampleServiceOptions
{
    [Required]
    public string ServiceName { get; set; } = "OrdersApi";
}

sealed class EmailQueuedHandler : IDomainEventHandler<OrderCreatedDomainEvent>
{
    public Task HandleAsync(OrderCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

sealed class SmsQueuedHandler : IDomainEventHandler<OrderCreatedDomainEvent>
{
    public Task HandleAsync(OrderCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

sealed class HubStatusPushedHandler : IDomainEventHandler<OrderCreatedDomainEvent>
{
    public Task HandleAsync(OrderCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
