using Microsoft.EntityFrameworkCore;

namespace Receipt.EntityFrameworkCore;

public static class ReceiptDbContextExtensions
{
    public static ModelBuilder ApplyReceiptConfigurations(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ReceiptRecordEntityConfiguration());
        modelBuilder.ApplyConfiguration(new ReceiptConsequenceEntityConfiguration());
        return modelBuilder;
    }
}
