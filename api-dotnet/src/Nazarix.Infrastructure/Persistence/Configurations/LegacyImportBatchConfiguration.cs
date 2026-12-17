using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nazarix.Domain;

namespace Nazarix.Infrastructure.Persistence.Configurations;

public sealed class LegacyImportBatchConfiguration : IEntityTypeConfiguration<LegacyImportBatch>
{
    public void Configure(EntityTypeBuilder<LegacyImportBatch> builder)
    {
        builder.ToTable("LegacyImportBatches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SourceDatabaseName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.SourceFileSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.SourceSchemaVariant).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ExecutedAtUtc).IsRequired();

        builder.HasMany(x => x.Records)
            .WithOne(x => x.Batch)
            .HasForeignKey(x => x.LegacyImportBatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
