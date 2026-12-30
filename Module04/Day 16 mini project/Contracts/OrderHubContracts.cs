namespace Day16MiniProject.Contracts;

public sealed record OrderSummaryRecord(
    int OrderId,
    string OwnerUserId,
    string Status,
    DateTimeOffset UpdatedAtUtc
);

// Minimal change DTO pushed over SignalR: carries a status change rather than a full entity/record,
// with no tokens, personal data, or customer identifiers.
public sealed record OrderStatusChangeDto(
    int OrderId,
    string PreviousStatus,
    string CurrentStatus,
    DateTimeOffset ChangedAtUtc
);
