using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Receipt.AspNetCore;

public sealed class ReceiptEndpointFilter<TRequest>
{
    private readonly ReceiptOptions _options;

    public ReceiptEndpointFilter(ReceiptOptions options)
    {
        _options = options;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var httpContext = context.HttpContext;
        var services = httpContext.RequestServices;
        var logger = services.GetRequiredService<ILogger<ReceiptEndpointFilter<TRequest>>>();
        var meter = services.GetService<ReceiptMeter>();

        var keyValue = ExtractKey(httpContext);
        if (keyValue is null)
        {
            return ReceiptProblemDetails.KeyRequired();
        }

        var idempotencyKey = new IdempotencyKey(keyValue);
        var scopeKey = ResolveScope(httpContext);
        var keyHash = HashForLog(idempotencyKey.Value);
        var scopeHash = HashForLog(scopeKey.Value);

        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        var hasher = services.GetRequiredService<IFingerprintHasher>();
        var fingerprint = FingerprintHelper.Compute(
            request,
            _options.FingerprintProjection,
            hasher
        );

        var store = services.GetRequiredService<IReceiptStore>();
        var clock = services.GetRequiredService<IReceiptClock>();

        var dbContext = ResolveDbContext(services);
        await using var tx = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var reservation = await store.TryReserveAsync(
                _options.OperationName!,
                scopeKey,
                idempotencyKey,
                fingerprint,
                clock.UtcNow.Add(_options.ExpiresAfter!.Value)
            );

            switch (reservation.Status)
            {
                case ReservationStatus.Replay:
                    LogStructured(
                        logger,
                        "reserve.duplicate_completed",
                        _options.OperationName!,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    meter?.DuplicateCompletedReservations.Add(
                        1,
                        OperationTag(_options.OperationName!)
                    );
                    LogStructured(
                        logger,
                        "replay.success",
                        _options.OperationName!,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    meter?.ReceiptsReplayed.Add(1, OperationTag(_options.OperationName!));
                    await tx.CommitAsync();
                    return ReceiptResponseCapture.BuildReplayResult(
                        reservation.ReplayedResponse!,
                        httpContext
                    );

                case ReservationStatus.FingerprintMismatch:
                    LogStructured(
                        logger,
                        "reserve.fingerprint_mismatch",
                        _options.OperationName!,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    await tx.RollbackAsync();
                    meter?.FingerprintMismatches.Add(1, OperationTag(_options.OperationName!));
                    return ReceiptProblemDetails.FingerprintMismatch();

                case ReservationStatus.InProgress:
                    LogStructured(
                        logger,
                        "reserve.duplicate_in_progress",
                        _options.OperationName!,
                        keyHash,
                        scopeHash,
                        reservation.ReceiptId
                    );
                    meter?.DuplicateInProgressReservations.Add(
                        1,
                        OperationTag(_options.OperationName!)
                    );
                    await tx.RollbackAsync();
                    return ReceiptProblemDetails.OperationInProgress();
            }

            LogStructured(
                logger,
                "reserve.new",
                _options.OperationName!,
                keyHash,
                scopeHash,
                reservation.ReceiptId
            );
            meter?.ReceiptsReserved.Add(1, OperationTag(_options.OperationName!));

            var result = await next(context);

            var statusCode = (result as IStatusCodeHttpResult)?.StatusCode ?? 200;
            if (statusCode >= 400)
            {
                LogStructured(
                    logger,
                    "handler.failed",
                    _options.OperationName!,
                    keyHash,
                    scopeHash,
                    reservation.ReceiptId
                );
                meter?.HandlerFailures.Add(1, OperationTag(_options.OperationName!));
                await tx.RollbackAsync();
                return result;
            }

            EntityEntry? createdEntry = null;
            if (_options.CreatedResourceType is not null)
            {
                createdEntry = SnapshotCreatedEntry(dbContext, _options.CreatedResourceType);
            }

            await dbContext.SaveChangesAsync(httpContext.RequestAborted);

            CapturedResource? primaryResource = null;
            if (createdEntry is not null)
            {
                primaryResource = ExtractPrimaryKey(createdEntry);
            }

            var response = ReceiptResponseCapture.Capture(result);
            await store.CompleteAsync(reservation.ReceiptId!.Value, response, primaryResource);

            LogStructured(
                logger,
                "complete.success",
                _options.OperationName!,
                keyHash,
                scopeHash,
                reservation.ReceiptId
            );
            meter?.ReceiptsCompleted.Add(1, OperationTag(_options.OperationName!));

            await tx.CommitAsync();
            return result;
        }
        catch (OperationCanceledException)
        {
            await tx.RollbackAsync();
            throw;
        }
        catch
        {
            LogStructured(
                logger,
                "complete.failure",
                _options.OperationName!,
                keyHash,
                scopeHash,
                null
            );
            meter?.CompletionFailures.Add(1, OperationTag(_options.OperationName!));
            await tx.RollbackAsync();
            throw;
        }
    }

    private static string HashForLog(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..12];
    }

    private static void LogStructured(
        ILogger logger,
        string eventName,
        string opName,
        string keyHash,
        string scopeHash,
        Guid? receiptId
    )
    {
        logger.LogInformation(
            "[{Event}] op={Op} key={KeyHash} scope={ScopeHash} rid={ReceiptId}",
            eventName,
            opName,
            keyHash,
            scopeHash,
            receiptId?.ToString() ?? ""
        );
    }

    private static KeyValuePair<string, object?> OperationTag(string operationName) =>
        new("operation_name", operationName);

    private string? ExtractKey(HttpContext httpContext)
    {
        var headerName = _options.KeyHeaderName ?? "Idempotency-Key";
        if (!httpContext.Request.Headers.TryGetValue(headerName, out var values))
        {
            return null;
        }

        var value = values.FirstOrDefault();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private ScopeKey ResolveScope(HttpContext httpContext)
    {
        if (_options.ScopeResolver is null)
        {
            return ScopeKey.Global;
        }

        var scope = _options.ScopeResolver.Invoke(httpContext);
        return string.IsNullOrEmpty(scope) ? ScopeKey.Global : new ScopeKey(scope);
    }

    private DbContext ResolveDbContext(IServiceProvider services)
    {
        var dbContextType = _options.DbContextType;
        if (dbContextType is null)
        {
            throw new InvalidOperationException(
                "UseSameTransactionAs<TDbContext>() is required. Call it in the WithReceipt configuration."
            );
        }

        return (DbContext)services.GetRequiredService(dbContextType);
    }

    private static EntityEntry SnapshotCreatedEntry(DbContext dbContext, Type resourceType)
    {
        var added = dbContext
            .ChangeTracker.Entries()
            .Where(e => e.Entity.GetType() == resourceType && e.State == EntityState.Added)
            .ToList();

        if (added.Count == 0)
        {
            throw new InvalidOperationException(
                $"Declared ReplayCreatedResource<{resourceType.Name}> but no {resourceType.Name} was added."
            );
        }

        if (added.Count > 1)
        {
            throw new InvalidOperationException(
                $"Declared ReplayCreatedResource<{resourceType.Name}> but multiple {resourceType.Name} entities were added."
            );
        }

        return added[0];
    }

    private static CapturedResource ExtractPrimaryKey(EntityEntry entry)
    {
        var resourceType = entry.Entity.GetType();
        var pk = entry.Metadata.FindPrimaryKey();
        if (pk is null)
        {
            throw new InvalidOperationException(
                $"Entity {resourceType.Name} has no primary key defined."
            );
        }

        var keyValue = pk
            .Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString())
            .FirstOrDefault();

        return new CapturedResource(resourceType.Name, keyValue ?? "unknown");
    }
}
