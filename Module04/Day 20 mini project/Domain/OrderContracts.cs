namespace Day20MiniProject.Domain;

public sealed record OrderRecord(
    int OrderId,
    string OwnerUserId,
    string Status,
    decimal TotalEtb,
    DateTimeOffset CreatedAtUtc
);

public sealed record OrderPlacedEvent(
    int OrderId,
    string OwnerUserId,
    decimal TotalEtb,
    DateTimeOffset OccurredAtUtc
);

public sealed record OrderStatusChangeDto(
    int OrderId,
    string PreviousStatus,
    string CurrentStatus,
    DateTimeOffset ChangedAtUtc
);

public sealed record ComplaintRecord(
    Guid ComplaintId,
    int OrderId,
    string Text,
    string Category,
    DateTimeOffset CreatedAtUtc
);

public interface IOrderStore
{
    Task<OrderRecord> CreateAsync(string ownerUserId, decimal totalEtb, DateTimeOffset nowUtc, CancellationToken ct);
    Task<OrderRecord?> GetAsync(int orderId, CancellationToken ct);
    Task<IReadOnlyList<OrderRecord>> ListAsync(CancellationToken ct);
}

public interface IOrderEventSink
{
    Task OnOrderPlacedAsync(OrderPlacedEvent evt, CancellationToken ct);
    Task OnEmailQueuedAsync(OrderPlacedEvent evt, CancellationToken ct);
    Task OnSmsQueuedAsync(OrderPlacedEvent evt, CancellationToken ct);
    Task OnHubStatusPushedAsync(OrderStatusChangeDto dto, CancellationToken ct);
    int FiveStepCount { get; }
}
