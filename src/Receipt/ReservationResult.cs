namespace Receipt;

public enum ReservationStatus
{
    Reserved,
    Replay,
    FingerprintMismatch,
    InProgress,
}

public sealed record ReservationResult
{
    public ReservationStatus Status { get; init; }
    public Guid? ReceiptId { get; init; }
    public ReceiptSnapshot? Snapshot { get; init; }
    public CapturedResponse? ReplayedResponse { get; init; }
    public string? ErrorCode { get; init; }

    public static ReservationResult Reserved(Guid receiptId) =>
        new() { Status = ReservationStatus.Reserved, ReceiptId = receiptId };

    public static ReservationResult Replay(ReceiptSnapshot snapshot, CapturedResponse response) =>
        new()
        {
            Status = ReservationStatus.Replay,
            Snapshot = snapshot,
            ReplayedResponse = response,
        };

    public static ReservationResult FingerprintMismatch(ReceiptSnapshot snapshot) =>
        new()
        {
            Status = ReservationStatus.FingerprintMismatch,
            Snapshot = snapshot,
            ErrorCode = ReceiptErrors.FingerprintMismatch,
        };

    public static ReservationResult InProgress(ReceiptSnapshot snapshot) =>
        new()
        {
            Status = ReservationStatus.InProgress,
            Snapshot = snapshot,
            ErrorCode = ReceiptErrors.OperationInProgress,
        };
}
