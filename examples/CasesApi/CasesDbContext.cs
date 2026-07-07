using Microsoft.EntityFrameworkCore;
using Receipt.EntityFrameworkCore;

namespace CasesApi;

public sealed class CasesDbContext : DbContext
{
    public CasesDbContext(DbContextOptions<CasesDbContext> options)
        : base(options) { }

    public DbSet<Case> Cases => Set<Case>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyReceiptConfigurations();
        modelBuilder.ApplyConfiguration(new CaseConfiguration());
    }
}
