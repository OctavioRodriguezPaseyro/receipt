using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Receipt;

/// <summary>
/// Universal receipt lifecycle runner. Owns the reserve-execute-complete
/// flow, transaction boundary, structured logging, and meter instrumentation.
/// Transport-agnostic — any host adapter calls this with extracted inputs.
/// </summary>
public sealed class ReceiptRunner
{
    private readonly IReceiptStore _store;
    private readonly IReceiptClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReceiptMeter _meter;
    private readonly ILogger<ReceiptRunner> _logger;

    public ReceiptRunner(
        IReceiptStore store,
        IReceiptClock clock,
        IUnitOfWork unitOfWork,
        ReceiptMeter meter,
        ILogger<ReceiptRunner> logger
    )
    {
        _store = store;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _meter = meter;
        _logger = logger;
    }

    public async Task<ReceiptOutcome> ExecuteAsync(
        string operationName,
        IdempotencyKey key,
        ScopeKey scope,
        RequestFingerprint fingerprint,
        TimeSpan expiresAfter,
        Func<Task<HandlerExecution>> execute,
        CancellationToken ct = default
    )
    {
        var keyHash = HashForLog(key.Value);
        var scopeHash = HashForLog(scope.Value);
        var opTag = new KeyValuePair<string, object?>("operation_name", operationName);

        await _unitOfWork.BeginAsync(ct);

        try
        {
            var reservation = await _store.TryReserveAsync(
                operationName,
                scope,
                key,
                fingerprint,
                _clock.UtcNow.Add(expiresAfter),
                ct
            );

            switch (reservation.Status)
            {
                case ReservationStatus.Replay:
                    Log(
                        "reserve.duplicate_completed",
                        operationName,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    _meter.DuplicateCompletedReservations.Add(1, opTag);
                    Log("replay.success", operationName, keyHash, scopeHash, reservation.ReceiptId);
                    _meter.ReceiptsReplayed.Add(1, opTag);
                    await _unitOfWork.CommitAsync(ct);
                    var snapshot = reservation.Snapshot!;
                    return ReceiptOutcome.Replay(snapshot.Outcome!, snapshot.PrimaryResource);

                case ReservationStatus.FingerprintMismatch:
                    Log(
                        "reserve.fingerprint_mismatch",
                        operationName,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    _meter.FingerprintMismatches.Add(1, opTag);
                    await _unitOfWork.RollbackAsync(ct);
                    return ReceiptOutcome.FingerprintMismatch();

                case ReservationStatus.InProgress:
                    Log(
                        "reserve.duplicate_in_progress",
                        operationName,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    _meter.DuplicateInProgressReservations.Add(1, opTag);
                    await _unitOfWork.RollbackAsync(ct);
                    return ReceiptOutcome.InProgress();
            }

            Log("reserve.new", operationName, keyHash, scopeHash, reservation.ReceiptId);
            _meter.ReceiptsReserved.Add(1, opTag);

            var execution = await execute();

            if (execution.Outcome is null)
            {
                Log("handler.failed", operationName, keyHash, scopeHash, reservation.ReceiptId);
                _meter.HandlerFailures.Add(1, opTag);
                await _unitOfWork.RollbackAsync(ct);
                return ReceiptOutcome.HandlerError();
            }

            await _store.CompleteAsync(
                reservation.ReceiptId!.Value,
                execution.Outcome,
                execution.Resource,
                ct
            );

            Log("complete.success", operationName, keyHash, scopeHash, reservation.ReceiptId);
            _meter.ReceiptsCompleted.Add(1, opTag);

            await _unitOfWork.CommitAsync(ct);
            return ReceiptOutcome.Executed(execution.Outcome, execution.Resource);
        }
        catch (OperationCanceledException)
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
        catch
        {
            Log("complete.failure", operationName, keyHash, scopeHash, null);
            _meter.CompletionFailures.Add(1, opTag);
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }

    private static string HashForLog(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..12];
    }

    private void Log(
        string eventName,
        string opName,
        string keyHash,
        string scopeHash,
        Guid? receiptId
    )
    {
        _logger.LogInformation(
            "[{Event}] op={Op} key={KeyHash} scope={ScopeHash} rid={ReceiptId}",
            eventName,
            opName,
            keyHash,
            scopeHash,
            receiptId?.ToString() ?? ""
        );
    }
}
