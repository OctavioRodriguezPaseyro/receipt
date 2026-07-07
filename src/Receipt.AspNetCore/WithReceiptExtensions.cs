using Microsoft.AspNetCore.Http;
using Receipt;
using Receipt.AspNetCore;

namespace Microsoft.AspNetCore.Builder;

public static class WithReceiptExtensions
{
    public static RouteHandlerBuilder WithReceipt<TRequest>(
        this RouteHandlerBuilder builder,
        Action<ReceiptOptionsBuilder<TRequest>> configure
    )
    {
        var optionsBuilder = new ReceiptOptionsBuilder<TRequest>();
        configure(optionsBuilder);
        var options = optionsBuilder.Build();

        return builder.AddEndpointFilterFactory(
            (_, next) =>
            {
                var filter = new ReceiptEndpointFilter<TRequest>(options);
                return ctx => filter.InvokeAsync(ctx, next);
            }
        );
    }
}
