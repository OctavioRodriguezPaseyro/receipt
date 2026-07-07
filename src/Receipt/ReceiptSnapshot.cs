namespace Receipt;

public sealed record ReceiptSnapshot(
    Guid Id,
    string OperationName,
    ScopeKey ScopeKey,
    IdempotencyKey IdempotencyKey,
    RequestFingerprint FingerprintHash,
    ReceiptStatus Status,
    CommandOutcome? Outcome,
    CapturedResource? PrimaryResource,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset ExpiresAt,
    string? ErrorCode
);
