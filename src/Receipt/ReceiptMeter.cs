using System.Diagnostics.Metrics;

namespace Receipt;

/// <summary>
/// Instruments for receipt lifecycle observability. Register as a singleton
/// via <c>AddEntityFrameworkReceipt</c>. Counters mirror the structured receipt
/// lifecycle log events. Endpoint lifecycle counters include an
/// <c>operation_name</c> tag; cleanup is process-wide and has no endpoint tag.
/// </summary>
public sealed class ReceiptMeter : IDisposable
{
    public const string MeterName = "Receipt";
    private readonly Meter _meter;

    public ReceiptMeter()
    {
        _meter = new Meter(MeterName, "1.0.0");

        ReceiptsReserved = _meter.CreateCounter<int>(
            "receipt.reserved",
            unit: "{receipt}",
            description: "New receipts reserved (first-time operation)."
        );
        DuplicateCompletedReservations = _meter.CreateCounter<int>(
            "receipt.duplicate_completed",
            unit: "{receipt}",
            description: "Duplicate reservation attempts that matched a completed receipt."
        );
        DuplicateInProgressReservations = _meter.CreateCounter<int>(
            "receipt.duplicate_in_progress",
            unit: "{receipt}",
            description: "Duplicate reservation attempts that found an in-progress receipt."
        );
        ReceiptsReplayed = _meter.CreateCounter<int>(
            "receipt.replayed",
            unit: "{replay}",
            description: "Prior completions replayed to concurrent or retried callers."
        );
        FingerprintMismatches = _meter.CreateCounter<int>(
            "receipt.fingerprint_mismatches",
            unit: "{mismatch}",
            description: "Reservation attempts whose request fingerprint differs from the stored receipt."
        );
        ReceiptsCompleted = _meter.CreateCounter<int>(
            "receipt.completed",
            unit: "{receipt}",
            description: "Receipts marked completed after the handler succeeded."
        );
        CompletionFailures = _meter.CreateCounter<int>(
            "receipt.completion_failures",
            unit: "{failure}",
            description: "Receipt transactions rolled back because completion failed."
        );
        HandlerFailures = _meter.CreateCounter<int>(
            "receipt.handler_failures",
            unit: "{failure}",
            description: "Handlers that returned a non-success status before receipt completion."
        );
        ReceiptsExpired = _meter.CreateCounter<int>(
            "receipt.expired",
            unit: "{receipt}",
            description: "Expired receipts purged by the cleanup worker."
        );
    }

    /// <summary>Fires at the <c>reserve.new</c> log point.</summary>
    public Counter<int> ReceiptsReserved { get; }

    /// <summary>Fires at the <c>reserve.duplicate_completed</c> log point.</summary>
    public Counter<int> DuplicateCompletedReservations { get; }

    /// <summary>Fires at the <c>reserve.duplicate_in_progress</c> log point.</summary>
    public Counter<int> DuplicateInProgressReservations { get; }

    /// <summary>Fires at the <c>replay.success</c> log point.</summary>
    public Counter<int> ReceiptsReplayed { get; }

    /// <summary>Fires at the <c>reserve.fingerprint_mismatch</c> log point.</summary>
    public Counter<int> FingerprintMismatches { get; }

    /// <summary>Fires at the <c>complete.success</c> log point.</summary>
    public Counter<int> ReceiptsCompleted { get; }

    /// <summary>Fires at the <c>complete.failure</c> log point.</summary>
    public Counter<int> CompletionFailures { get; }

    /// <summary>Fires at the <c>handler.failed</c> log point.</summary>
    public Counter<int> HandlerFailures { get; }

    /// <summary>Fires at the <c>cleanup.deleted</c> log point (value = count deleted).</summary>
    public Counter<int> ReceiptsExpired { get; }

    public void Dispose() => _meter.Dispose();
}
