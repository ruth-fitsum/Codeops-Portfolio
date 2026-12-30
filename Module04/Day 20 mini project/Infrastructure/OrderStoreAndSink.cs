using System.Collections.Concurrent;
using Day20MiniProject.Domain;

namespace Day20MiniProject.Infrastructure;

public sealed class ResilientOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<int, OrderRecord> _orders = new();
    private int _nextId = 100;

    public Task<OrderRecord> CreateAsync(string ownerUserId, decimal totalEtb, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var record = new OrderRecord(id, ownerUserId, "Confirmed", Math.Round(totalEtb, 2), nowUtc);
        _orders[id] = record;
        return Task.FromResult(record);
    }

    public Task<OrderRecord?> GetAsync(int orderId, CancellationToken ct)
        => Task.FromResult(_orders.TryGetValue(orderId, out var r) ? r : null);

    public Task<IReadOnlyList<OrderRecord>> ListAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<OrderRecord>>(_orders.Values.OrderBy(o => o.OrderId).ToArray());
}

public sealed class FiveStepOrderEventSink : IOrderEventSink
{
    private int _stepCount;
    public int FiveStepCount => Volatile.Read(ref _stepCount);

    public Task OnOrderPlacedAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        Interlocked.Increment(ref _stepCount); // Step 2: event raised
        return Task.CompletedTask;
    }

    public Task OnEmailQueuedAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        Interlocked.Increment(ref _stepCount); // Step 3: email queued
        return Task.CompletedTask;
    }

    public Task OnSmsQueuedAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        Interlocked.Increment(ref _stepCount); // Step 4: SMS queued
        return Task.CompletedTask;
    }

    public Task OnHubStatusPushedAsync(OrderStatusChangeDto dto, CancellationToken ct)
    {
        Interlocked.Increment(ref _stepCount); // Step 5: live hub status pushed
        return Task.CompletedTask;
    }

    public void RecordPersisted() => Interlocked.Increment(ref _stepCount); // Step 1: order persisted
}
