using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CasesApi;

public sealed class CaseConfiguration : IEntityTypeConfiguration<Case>
{
    public void Configure(EntityTypeBuilder<Case> builder)
    {
        builder.ToTable("cases");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(256);

        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(4096);

        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
