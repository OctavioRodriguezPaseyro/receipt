using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Receipt.EntityFrameworkCore;

public static class ReceiptEfServiceCollectionExtensions
{
    public static IServiceCollection AddEntityFrameworkReceipt<TDbContext>(
        this IServiceCollection services
    )
        where TDbContext : DbContext
    {
        services.AddSingleton<IReceiptClock, SystemClock>();
        services.AddSingleton<IFingerprintHasher, Sha256FingerprintHasher>();
        services.AddSingleton<ReceiptMeter>();
        services.AddScoped<IReceiptStore, EfReceiptStore<TDbContext>>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork<TDbContext>>();
        services.AddScoped<ReceiptRunner>();
        services.AddHostedService<ReceiptCleanupWorker<TDbContext>>();
        return services;
    }
}
