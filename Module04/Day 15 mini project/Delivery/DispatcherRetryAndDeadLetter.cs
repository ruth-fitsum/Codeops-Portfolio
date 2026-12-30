using System.Collections.Concurrent;
using Day15MiniProject.Abstractions;

namespace Day15MiniProject.Delivery;

public sealed class InMemoryPreferenceStore : INotificationPreferenceStore
{
    private readonly Dictionary<(string UserId, NotificationChannelKind Channel), bool> _prefs = [];

    public void SetPreference(string userId, NotificationChannelKind channel, bool enabled)
        => _prefs[(userId, channel)] = enabled;

    public bool IsChannelEnabled(string recipientId, NotificationChannelKind channel)
        => _prefs.TryGetValue((recipientId, channel), out var enabled) ? enabled : true;
}

public sealed class InMemoryDeadLetterStore : IDeadLetterStore
{
    private readonly ConcurrentBag<DeadLetterEntry> _entries = [];

    public IReadOnlyList<DeadLetterEntry> Entries => _entries.ToArray();

    public Task RecordAsync(DeadLetterEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Add(entry);
        return Task.CompletedTask;
    }
}

public sealed class NotificationDispatcher(
    IEnumerable<INotificationChannel> channels,
    INotificationPreferenceStore preferences,
    IDeadLetterStore deadLetterStore,
    int maxAttempts = 5,
    TimeSpan? baseDelay = null,
    Func<NotificationChannelKind, int, bool>? faultInjector = null)
{
    private readonly Dictionary<NotificationChannelKind, INotificationChannel> _channels =
        channels.ToDictionary(c => c.Channel);

    // Tracks per-(IdempotencyKey + Channel) delivery completion so retries produce at most one message.
    private readonly ConcurrentDictionary<string, byte> _deliveredKeys = new();
    private readonly TimeSpan _baseDelay = baseDelay ?? TimeSpan.FromMilliseconds(25);

    public int DeliveredCount => _deliveredKeys.Count;

    public async Task DispatchAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default)
    {
        foreach (var (kind, channel) in _channels)
        {
            // Transactional messages are exempt from preferences; non-transactional respect preferences.
            if (!request.IsTransactional && !preferences.IsChannelEnabled(request.RecipientId, kind))
            {
                continue;
            }

            var deliveryKey = $"{request.IdempotencyKey}:{kind}";
            if (_deliveredKeys.ContainsKey(deliveryKey))
            {
                continue;
            }

            string lastError = string.Empty;
            bool succeeded = false;
            int attemptsUsed = 0;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                attemptsUsed = attempt;
                try
                {
                    if (faultInjector?.Invoke(kind, attempt) == true)
                    {
                        throw new TimeoutException($"Simulated transient failure on {kind} attempt {attempt}.");
                    }

                    await channel.SendAsync(request, cancellationToken);
                    _deliveredKeys.TryAdd(deliveryKey, 0);
                    succeeded = true;
                    break;
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    if (attempt < maxAttempts)
                    {
                        var delay = TimeSpan.FromMilliseconds(
                            _baseDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
                        await Task.Delay(delay, cancellationToken);
                    }
                }
            }

            if (!succeeded)
            {
                await deadLetterStore.RecordAsync(new DeadLetterEntry(
                    IdempotencyKey: deliveryKey,
                    EventName: request.EventName,
                    Channel: kind,
                    RecipientId: request.RecipientId,
                    Attempts: attemptsUsed,
                    LastError: lastError,
                    FailedAtUtc: DateTimeOffset.UtcNow
                ), cancellationToken);
            }
        }
    }
}
