# Day 18 — Background Workers, Bounded Channels, Concurrency & Shutdown Safety

## Job Map (Exercise 1)
| Deferred Job | Queue / Mechanism | Loss Consequence if Lost in Memory | Mitigation / Durability Rule |
| :--- | :--- | :--- | :--- |
| Order email dispatch | Bounded `Channel<EmailJob>` (`capacity = 256`, `Wait`) | Customer misses order confirmation email if process crashes before drain | Enqueue after order commit; pair with durable outbox/retry in production |
| Complaint AI classification | Bounded `Channel<ClassificationJob>` (`capacity = 512`, `Wait`) | Complaint remains uncategorized (`Other`) until manual triage; core complaint is already saved | Complaint stored and `201 Created` returned before enqueueing |
| Hourly orphaned-file sweeper | `PeriodicTimer` / `Task.Delay(1h, stoppingToken)` inside `BackgroundService` | Unreferenced orphan files remain on disk slightly longer until next run | Idempotent sweep; safe to skip/retry on next hourly tick |

## Exercise Notes & Findings
- **Exercise 3 (Scoped `DbContext` vs. `IServiceScopeFactory`):** Injecting a scoped `DbContext` directly into a singleton `BackgroundService` fails at startup/resolution with an `InvalidOperationException` (captive dependency / cannot consume scoped service from singleton). Always inject `IServiceScopeFactory` and create a scope per job.
- **Exercise 4 (Moving Email Send Off Request Path):** Moving `.eml` writing out of the HTTP handler into the bounded queue lets the endpoint return `201 Created` immediately without waiting on file I/O, shifting send latency to `NotificationWorker`.
- **Exercise 5 (Shutdown with `stoppingToken`):** Passing `stoppingToken` into `Task.Delay(TimeSpan.FromHours(1), stoppingToken)` cancels the delay immediately on host shutdown instead of blocking until the hour expires.
- **Exercise 6 (Singleton Counter: `_count++` vs. `Interlocked.Increment`):** Under 50 concurrent requests, a plain `_count++` can lose increments due to non-atomic read-modify-write races; `Interlocked.Increment(ref _count)` guarantees all 50 increments are recorded accurately.
- **Exercise 7 (`.Result` and `.Wait()` Audit):** Replaced blocking `.Result` / `.Wait()` calls with `await` across async code paths (count of occurrences found and fixed is tracked in the audit summary).
- **Exercise 8 (Request `CancellationToken` vs. Background Job Token):** Passing an HTTP request's `CancellationToken` into a background job cancels the queued job as soon as the client disconnects or the HTTP request finishes; create a linked/background token (`CancellationToken.None` or host `stoppingToken`) for deferred background work instead.
