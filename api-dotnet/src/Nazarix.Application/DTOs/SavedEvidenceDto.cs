using Nazarix.Domain;

namespace Nazarix.Application.DTOs;

public sealed record SavedEvidenceDto(
    Guid Id,
    Guid OwnerId,
    string EvidenceId,
    string RuleId,
    string Category,
    string Severity,
    string Evidence,
    string Context,
    int SourceStart,
    int SourceEnd,
    string Explanation,
    string Recommendation,
    string? PageUrl,
    string ReviewStatus,
    DateTime SavedAtUtc,
    string? RowVersion = null)
{
    public static SavedEvidenceDto FromEntity(SavedEvidence entity) =>
        new(
            entity.Id,
            entity.OwnerId,
            entity.EvidenceId,
            entity.RuleId,
            entity.Category,
            entity.Severity,
            entity.Evidence,
            entity.Context,
            entity.SourceStart,
            entity.SourceEnd,
            entity.Explanation,
            entity.Recommendation,
            entity.PageUrl,
            entity.ReviewStatus,
            entity.SavedAtUtc,
            entity.RowVersion.Length > 0
                ? Convert.ToBase64String(entity.RowVersion)
                : null);
}

public sealed record EvidenceListResponse(
    int TotalRecords,
    IReadOnlyList<SavedEvidenceDto> Records);
