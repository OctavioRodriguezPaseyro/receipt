namespace Receipt.AspNetCore;

public static class ReceiptKeyExtensions
{
    public static ReceiptOptionsBuilder<TRequest> KeyFromHeader<TRequest>(
        this ReceiptOptionsBuilder<TRequest> builder,
        string headerName = "Idempotency-Key"
    )
    {
        return builder.KeyFrom(headerName);
    }
}
