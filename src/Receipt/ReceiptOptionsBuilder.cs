namespace Receipt;

public sealed class ReceiptOptionsBuilder<TRequest>
{
    private ReceiptOptions _options = new();

    public ReceiptOptions Build()
    {
        if (_options.ExpiresAfter is null)
        {
            throw new InvalidOperationException(
                "ExpiresAfter must be configured. Call .ExpiresAfter(TimeSpan) in the WithReceipt configuration."
            );
        }

        return _options;
    }

    public ReceiptOptionsBuilder<TRequest> Operation(string operationName)
    {
        _options = _options with { OperationName = operationName };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> ScopedBy(Func<object?, string?> resolver)
    {
        _options = _options with { ScopeResolver = resolver };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> KeyFromHeader(string headerName)
    {
        _options = _options with { KeyHeaderName = headerName };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> Fingerprint(Func<TRequest, object?> projection)
    {
        _options = _options with { FingerprintProjection = obj => projection((TRequest)obj!) };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> FingerprintBody()
    {
        return Fingerprint(req => req!);
    }

    public ReceiptOptionsBuilder<TRequest> ReplayCreatedResource<T>()
        where T : class
    {
        _options = _options with { CreatedResourceType = typeof(T) };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> UseSameTransactionAs<TDbContext>()
    {
        _options = _options with { DbContextType = typeof(TDbContext) };
        return this;
    }

    public ReceiptOptionsBuilder<TRequest> ExpiresAfter(TimeSpan duration)
    {
        _options = _options with { ExpiresAfter = duration };
        return this;
    }
}
