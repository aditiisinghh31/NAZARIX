using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;

namespace Nazarix.Infrastructure.Persistence.Configurations;

public sealed class SavedEvidenceConfiguration
    : IEntityTypeConfiguration<SavedEvidence>
{
    public void Configure(EntityTypeBuilder<SavedEvidence> builder)
    {
        builder.ToTable("SavedEvidence");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OwnerId)
            .IsRequired();

        builder.Property(x => x.EvidenceId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.RuleId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Severity)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.Evidence)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.Context)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.Explanation)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.Recommendation)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.PageUrl)
            .HasMaxLength(2048);

        builder.Property(x => x.ReviewStatus)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue(ReviewStatuses.NeedsReview);

        builder.Property(x => x.SavedAtUtc)
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.OwnerId);
        builder.HasIndex(x => new { x.OwnerId, x.SavedAtUtc });
        builder.HasIndex(x => x.SavedAtUtc);
        builder.HasIndex(x => x.ReviewStatus);
    }
}
