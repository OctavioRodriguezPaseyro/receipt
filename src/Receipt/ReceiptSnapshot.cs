namespace Receipt;

public sealed record ReceiptSnapshot(
    Guid Id,
    string OperationName,
    ScopeKey ScopeKey,
    IdempotencyKey IdempotencyKey,
    RequestFingerprint FingerprintHash,
    ReceiptStatus Status,
    CapturedResponse? Response,
    CapturedResource? PrimaryResource,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset ExpiresAt,
    string? ErrorCode
);
