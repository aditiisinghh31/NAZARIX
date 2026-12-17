using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Domain;

namespace Nazarix.Application.Services;

public enum EvidenceAccessStatus
{
    Success,
    NotFound,
    Forbidden,
    Conflict
}

public sealed record EvidenceOperationResult<T>(
    EvidenceAccessStatus Status,
    T? Value = default);

public interface IEvidenceService
{
    Task<SavedEvidenceDto> CreateAsync(
        Guid ownerId,
        CreateSavedEvidenceRequest request,
        CancellationToken cancellationToken = default);

    Task<EvidenceListResponse> GetAllForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<EvidenceListResponse> GetAllForAuditAsync(
        CancellationToken cancellationToken = default);

    Task<EvidenceOperationResult<SavedEvidenceDto>> GetByIdForOwnerAsync(
        Guid id,
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<EvidenceOperationResult<SavedEvidenceDto>> UpdateReviewStatusForOwnerAsync(
        Guid id,
        Guid ownerId,
        UpdateEvidenceReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<EvidenceAccessStatus> DeleteForOwnerAsync(
        Guid id,
        Guid ownerId,
        CancellationToken cancellationToken = default);

    Task<int> DeleteAllForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);
}

public sealed class EvidenceService(ISavedEvidenceRepository repository)
    : IEvidenceService
{
    private static readonly string[] CanonicalSeverities = ["High", "Medium", "Low"];

    public async Task<SavedEvidenceDto> CreateAsync(
        Guid ownerId,
        CreateSavedEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedSeverity = CanonicalSeverities.FirstOrDefault(
            s => string.Equals(s, request.Severity.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? request.Severity.Trim();

        var entity = new SavedEvidence(
            ownerId: ownerId,
            evidenceId: request.EvidenceId,
            ruleId: request.RuleId,
            category: request.Category,
            severity: normalizedSeverity,
            evidence: request.Evidence,
            context: request.Context ?? string.Empty,
            sourceStart: request.SourceStart,
            sourceEnd: request.SourceEnd,
            explanation: request.Explanation,
            recommendation: request.Recommendation,
            pageUrl: request.PageUrl,
            reviewStatus: request.ReviewStatus);

        await repository.AddAsync(entity, cancellationToken);
        return SavedEvidenceDto.FromEntity(entity);
    }

    public async Task<EvidenceListResponse> GetAllForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var items = await repository.GetAllByOwnerAsync(ownerId, cancellationToken);
        var dtos = items.Select(SavedEvidenceDto.FromEntity).ToList();
        return new EvidenceListResponse(dtos.Count, dtos);
    }

    public async Task<EvidenceListResponse> GetAllForAuditAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await repository.GetAllAsync(cancellationToken);
        var dtos = items.Select(SavedEvidenceDto.FromEntity).ToList();
        return new EvidenceListResponse(dtos.Count, dtos);
    }

    public async Task<EvidenceOperationResult<SavedEvidenceDto>> GetByIdForOwnerAsync(
        Guid id,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
            return new EvidenceOperationResult<SavedEvidenceDto>(EvidenceAccessStatus.NotFound);

        if (item.OwnerId != ownerId)
            return new EvidenceOperationResult<SavedEvidenceDto>(EvidenceAccessStatus.Forbidden);

        return new EvidenceOperationResult<SavedEvidenceDto>(
            EvidenceAccessStatus.Success,
            SavedEvidenceDto.FromEntity(item));
    }

    public async Task<EvidenceOperationResult<SavedEvidenceDto>> UpdateReviewStatusForOwnerAsync(
        Guid id,
        Guid ownerId,
        UpdateEvidenceReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
            return new EvidenceOperationResult<SavedEvidenceDto>(EvidenceAccessStatus.NotFound);

        if (item.OwnerId != ownerId)
            return new EvidenceOperationResult<SavedEvidenceDto>(EvidenceAccessStatus.Forbidden);

        byte[]? expectedRowVersion = null;
        if (!string.IsNullOrWhiteSpace(request.RowVersion))
        {
            expectedRowVersion = Convert.FromBase64String(request.RowVersion.Trim());
        }

        item.UpdateReviewStatus(request.ReviewStatus);

        try
        {
            await repository.UpdateAsync(item, expectedRowVersion, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return new EvidenceOperationResult<SavedEvidenceDto>(EvidenceAccessStatus.Conflict);
        }

        return new EvidenceOperationResult<SavedEvidenceDto>(
            EvidenceAccessStatus.Success,
            SavedEvidenceDto.FromEntity(item));
    }

    public async Task<EvidenceAccessStatus> DeleteForOwnerAsync(
        Guid id,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
            return EvidenceAccessStatus.NotFound;

        if (item.OwnerId != ownerId)
            return EvidenceAccessStatus.Forbidden;

        var deleted = await repository.DeleteAsync(id, cancellationToken);
        return deleted ? EvidenceAccessStatus.Success : EvidenceAccessStatus.NotFound;
    }

    public Task<int> DeleteAllForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default) =>
        repository.DeleteAllByOwnerAsync(ownerId, cancellationToken);
}
