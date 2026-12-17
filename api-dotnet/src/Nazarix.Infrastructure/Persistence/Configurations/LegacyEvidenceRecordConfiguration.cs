using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nazarix.Domain;

namespace Nazarix.Infrastructure.Persistence.Configurations;

public sealed class LegacyEvidenceRecordConfiguration : IEntityTypeConfiguration<LegacyEvidenceRecord>
{
    public void Configure(EntityTypeBuilder<LegacyEvidenceRecord> builder)
    {
        builder.ToTable("LegacyEvidenceRecords");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SourceDatabase).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RawPageUrl).HasMaxLength(2048);
        builder.Property(x => x.Category).HasMaxLength(120).IsRequired();
        builder.Property(x => x.IndicatorsJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.Explanation).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Confidence).HasPrecision(4, 3);
        builder.Property(x => x.ConfidenceLabel).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ReviewStatus).HasMaxLength(32).IsRequired();
        builder.Property(x => x.OriginalCreatedAtUtc).IsRequired();
        builder.Property(x => x.RawDetailsJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.ContentFingerprintSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DuplicateReviewStatus).HasMaxLength(32).IsRequired();

        builder.HasIndex(x => x.ContentFingerprintSha256);
        builder.HasIndex(x => x.LegacyImportBatchId);
    }
}
