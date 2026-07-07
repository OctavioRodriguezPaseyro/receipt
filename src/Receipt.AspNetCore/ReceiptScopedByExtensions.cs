using Microsoft.AspNetCore.Http;

namespace Receipt.AspNetCore;

public static class ReceiptScopedByExtensions
{
    public static ReceiptOptionsBuilder<TRequest> ScopedBy<TRequest>(
        this ReceiptOptionsBuilder<TRequest> builder,
        Func<HttpContext, string> resolver
    )
    {
        return builder.ScopedBy(ctx => resolver((HttpContext)ctx!));
    }
}
