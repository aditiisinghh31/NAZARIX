using Nazarix.Domain;

namespace Nazarix.Application.Abstractions;

/// <summary>
/// Persistence abstraction for <see cref="SavedEvidence"/> records.
/// </summary>
public interface ISavedEvidenceRepository
{
    Task AddAsync(
        SavedEvidence evidence,
        CancellationToken cancellationToken = default);

    Task<SavedEvidence?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SavedEvidence>> GetAllByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SavedEvidence>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        SavedEvidence evidence,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<int> DeleteAllByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);
}
