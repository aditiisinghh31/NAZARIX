using Microsoft.EntityFrameworkCore;
using Nazarix.Application.Abstractions;
using Nazarix.Domain;

namespace Nazarix.Infrastructure.Persistence.Repositories;

public sealed class LegacyEvidenceRepository(NazarixDbContext dbContext) : ILegacyEvidenceRepository
{
    public async Task<IReadOnlyList<LegacyImportBatch>> GetBatchesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.LegacyImportBatches
            .AsNoTracking()
            .OrderByDescending(x => x.ExecutedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LegacyEvidenceRecord>> GetRecordsAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        var bounded = Math.Clamp(limit, 1, 500);
        return await dbContext.LegacyEvidenceRecords
            .AsNoTracking()
            .OrderByDescending(x => x.OriginalCreatedAtUtc)
            .Take(bounded)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountRecordsAsync(CancellationToken cancellationToken = default)
        => await dbContext.LegacyEvidenceRecords.CountAsync(cancellationToken);

    public async Task<int> CountFlaggedDuplicatesAsync(CancellationToken cancellationToken = default)
        => await dbContext.LegacyEvidenceRecords
            .CountAsync(x => x.DuplicateReviewStatus == DuplicateReviewStatuses.FlaggedForReview, cancellationToken);
}
