using Nazarix.Domain;

namespace Nazarix.Application.Abstractions;

public interface ILegacyEvidenceRepository
{
    Task<IReadOnlyList<LegacyImportBatch>> GetBatchesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LegacyEvidenceRecord>> GetRecordsAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<int> CountRecordsAsync(CancellationToken cancellationToken = default);
    Task<int> CountFlaggedDuplicatesAsync(CancellationToken cancellationToken = default);
}
