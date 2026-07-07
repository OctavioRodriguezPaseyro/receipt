namespace Receipt;

public enum ReceiptOutcomeStatus
{
    Executed,
    HandlerError,
    Replayed,
    FingerprintMismatch,
    InProgress,
}

/// <summary>
/// Final result of the receipt lifecycle, returned by
/// <see cref="ReceiptRunner.ExecuteAsync" />. The host adapter maps this
/// to its transport-specific response shape.
/// </summary>
public sealed record ReceiptOutcome
{
    public ReceiptOutcomeStatus Status { get; init; }

    /// <summary>
    /// Opaque outcome payload. Populated on <see cref="ReceiptOutcomeStatus.Executed" />
    /// and <see cref="ReceiptOutcomeStatus.Replayed" />. Null on error paths.
    /// </summary>
    public CommandOutcome? Outcome { get; init; }

    /// <summary>
    /// Primary created resource captured during execution or replayed from
    /// a prior receipt. Null if resource capture was not configured.
    /// </summary>
    public CapturedResource? Resource { get; init; }

    public static ReceiptOutcome Executed(CommandOutcome outcome, CapturedResource? resource) =>
        new()
        {
            Status = ReceiptOutcomeStatus.Executed,
            Outcome = outcome,
            Resource = resource,
        };

    public static ReceiptOutcome HandlerError() =>
        new() { Status = ReceiptOutcomeStatus.HandlerError };

    public static ReceiptOutcome Replay(CommandOutcome outcome, CapturedResource? resource) =>
        new()
        {
            Status = ReceiptOutcomeStatus.Replayed,
            Outcome = outcome,
            Resource = resource,
        };

    public static ReceiptOutcome FingerprintMismatch() =>
        new() { Status = ReceiptOutcomeStatus.FingerprintMismatch };

    public static ReceiptOutcome InProgress() => new() { Status = ReceiptOutcomeStatus.InProgress };
}
