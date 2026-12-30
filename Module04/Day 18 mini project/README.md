# Day 18 Mini Project — Background Job System & Scheduled Jobs

## Job Map
| Work Item | Type | Queue / Schedule | Loss Consequence if Lost in Memory | Safeguards & Guarantees |
| :--- | :--- | :--- | :--- | :--- |
| Email dispatch | Queued job | Bounded `Channel<NotificationJob>` (`capacity = 512`, `Wait`) | Customer misses email if process crashes before drain | Enqueued with `CancellationToken.None` (never request token); processed in `NotificationWorker` with one scope per job via `IServiceScopeFactory` |
| SMS dispatch | Queued job | Bounded `Channel<NotificationJob>` (`capacity = 512`, `Wait`) | Customer misses SMS if process crashes before drain | Enqueued with `CancellationToken.None` (never request token); processed in `NotificationWorker` with one scope per job via `IServiceScopeFactory` |
| Complaint AI classification | Queued job | Bounded `Channel<ComplaintClassificationJob>` (`capacity = 512`, `Wait`) | Complaint remains `Other` until manual triage; core complaint already saved | Complaint stored and `201 Created` returned before enqueueing; `stoppingToken` passed to calls |
| Orphaned-file sweeper | Scheduled job | Runs hourly (`Task.Delay` / `PeriodicTimer` with `stoppingToken`) | Orphaned files remain on disk until next sweep | Idempotent file sweep; passes `stoppingToken` to every delay and call so shutdown is immediate |
| Daily digest | Scheduled job | Runs daily at `21:00` Addis Ababa time (`Africa/Addis_Ababa`, `UTC+3`) | Daily summary delayed until next scheduled run | Computes next `21:00` Addis local time; passes `stoppingToken` to delay and scoped execution |

## Architecture Guarantees
- **No `.Result` or `.Wait()`:** All asynchronous calls use `await`.
- **No captive scoped services:** `BackgroundService` constructors never inject scoped services; they inject `IServiceScopeFactory` and create one scope per job.
- **Bounded queues only:** All channels use `Channel.CreateBounded<T>` with explicit capacity.
- **Cancellation discipline:** Enqueued jobs never carry an HTTP request `CancellationToken`; `stoppingToken` reaches every delay and async call, allowing fast shutdown without waiting on timers.
- **Thread-safe state:** Singletons hold no unsynchronized mutable state; counters use `Interlocked` and concurrent structures use `ConcurrentDictionary` / `ConcurrentBag`.
