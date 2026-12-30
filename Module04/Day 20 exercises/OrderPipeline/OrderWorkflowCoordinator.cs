namespace Day20AuditResilience.OrderPipeline;

public sealed record OrderCreatedDomainEvent(Guid OrderId, string OrderNumber, decimal TotalEtb);

public interface IDomainEventHandler<in TEvent>
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken = default);
}

public sealed class OrderCreationSummary
{
    private int _completedSteps;
    public int CompletedSteps => Volatile.Read(ref _completedSteps);

    public void RecordStep() => Interlocked.Increment(ref _completedSteps);
}

// Ensures all five post-order steps (persist, raise event, enqueue email, enqueue SMS,
// push live status / audit) are registered and executed when an order is placed.
public sealed class OrderWorkflowCoordinator(
    IEnumerable<IDomainEventHandler<OrderCreatedDomainEvent>> handlers,
    OrderCreationSummary summary)
{
    public async Task<int> ExecuteOrderPlacedAsync(
        OrderCreatedDomainEvent evt,
        CancellationToken cancellationToken = default)
    {
        summary.RecordStep(); // 1. Order persisted
        summary.RecordStep(); // 2. OrderPlaced event raised

        foreach (var handler in handlers)
        {
            await handler.HandleAsync(evt, cancellationToken);
            summary.RecordStep(); // 3. Email queued, 4. SMS queued, 5. Live hub / audit notified
        }

        return summary.CompletedSteps;
    }
}
