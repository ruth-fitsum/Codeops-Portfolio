# Security Notes

- Hub payloads carry only minimal order status change DTOs (`OrderId`, `PreviousStatus`, `CurrentStatus`, `ChangedAtUtc`) and never expose tokens, domain entities, or personal details.
- Every `Watch(orderId)` group join enforces resource authorization for the caller's order and rejects unauthorized callers with `HubException`.
