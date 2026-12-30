# Day 20 — System Audit (`docs/AUDIT.md`)

| Capability | Current Status / Evidence | Gap or Risk |
| :--- | :--- | :--- |
| Authentication & JWT (`/hubs` scoped query token) | JWT bearer configured; `/hubs` query token gated by path check | Verify token lifetime/audience validation and missing/expired token `401` responses |
| Resource-level authorization (orders, menus, deliveries, hub `Watch`) | Ownership/role checks and `403` responses implemented on order/hub watch | Audit every controller action to confirm no IDOR/BOLA or `404`-vs-`403` leakage |
| DTO projection (`additionalProperties: false` on list endpoints) | List endpoints project DTOs rather than raw entities | Confirm no navigation properties or internal fields slip into any list or detail DTO |
| Notifications (`IEmailSender`, `INotificationChannel`, templates, prefs) | File `.eml` outbox, HTML-encoded templates, ETB + Addis time, transactional exemption | Ensure all event handlers are wired in DI and no subject line contains PII/amount/area |
| Live order hub (`OrderHub` at `/hubs/orders`) | `[Authorize]` hub, group join auth + `HubException`, reconnect re-join + HTTP refetch | Requires backplane when running multiple instances; verify no entity/PII in hub payloads |
| AI complaint classification (`IAiClient`, validation, cache, flag) | Typed `HttpClient` with timeout, `temperature = 0`, 4-step coercion to `Other`, hash cache | Confirm PII stripping runs before every call, failures are never cached, and prompts never log |
| Background jobs & scheduled tasks (`Channel<T>`, `21:00` EAT digest) | Bounded channels, `IServiceScopeFactory` per job, `stoppingToken` passed to delays | Eliminate any `.Result`/`.Wait()` calls and unsynchronized singleton mutable state |
| Regression suite & health/degradation observability | Postman/Newman collection + HTML report; need split liveness/readiness & degradation matrix | Add `ValidateOnStart`, `ValidateOnBuild`/`ValidateScopes`, liveness vs. readiness probes, and clean clone verification |
