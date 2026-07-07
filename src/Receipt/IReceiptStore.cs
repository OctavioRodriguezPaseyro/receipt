namespace Receipt;

public interface IReceiptStore
{
    public Task<ReservationResult> TryReserveAsync(
        string operationName,
        ScopeKey scopeKey,
        IdempotencyKey idempotencyKey,
        RequestFingerprint fingerprint,
        DateTimeOffset expiresAt,
        CancellationToken ct = default
    );

    public Task CompleteAsync(
        Guid receiptId,
        CapturedResponse response,
        CapturedResource? primaryResource,
        CancellationToken ct = default
    );

    public Task<ReceiptSnapshot?> FindAsync(
        string operationName,
        ScopeKey scopeKey,
        IdempotencyKey idempotencyKey,
        CancellationToken ct = default
    );

    public Task<int> DeleteExpiredAsync(
        DateTimeOffset now,
        int batchSize = 500,
        CancellationToken ct = default
    );
}
