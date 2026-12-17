using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;

namespace Nazarix.Infrastructure.Persistence;

public sealed class NazarixDbContext(DbContextOptions<NazarixDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<SavedEvidence> SavedEvidence => Set<SavedEvidence>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LegacyImportBatch> LegacyImportBatches => Set<LegacyImportBatch>();
    public DbSet<LegacyEvidenceRecord> LegacyEvidenceRecords => Set<LegacyEvidenceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(NazarixDbContext).Assembly);
    }
}
