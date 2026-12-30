# Day 20 System Audit (`docs/AUDIT.md`)

| Capability | Current Status | Gaps & Risks |
| :--- | :--- | :--- |
| Authentication & `/hubs` query-string token | JWT bearer enabled; query token gated to `/hubs` path | Ensure explicit auth metadata on every endpoint (`.RequireAuthorization()` or `.AllowAnonymous()`) |
| Resource authorization (orders, deliveries, hub `Watch`) | Owner/admin checks implemented with `403` and `HubException` | Ensure cross-user order/delivery reads consistently return `403` when authenticated but unauthorized |
| DTO projection & list schemas | List responses project DTOs without entity/secret fields | Keep list and hub DTOs strictly scoped so extra properties never leak |
| Order placement 5-step pipeline | Persists order, raises `OrderPlaced`, enqueues email & SMS, pushes hub status | Wire all 5 steps in one coordinator so order creation succeeds even if mail, AI, or storage is down |
| AI complaint classification | Typed `HttpClient`, explicit timeout, `temperature = 0`, 4-step coercion to `Other`, hash cache | Never cache failures; strip PII before prompt; never log prompt text |
| Background jobs & scheduled tasks | Bounded channels, `IServiceScopeFactory` per job, `stoppingToken` on delays, hourly sweep + `21:00` EAT digest | Remove any `.Result`/`.Wait()` and guard singleton state with `Interlocked`/concurrent types |
| Startup validation, health & docs | `ValidateOnStart`, `ValidateOnBuild`, `ValidateScopes`, `/health/live`, `/health/ready`, Newman suite | Regenerate `docs/openapi.json` and `docs/api-tests.html` with today's date (`2026-12-14`) |
