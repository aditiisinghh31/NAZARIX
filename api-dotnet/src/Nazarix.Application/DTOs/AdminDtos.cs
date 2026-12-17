using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed record AdminOverviewResponse(
    int TotalUsers,
    int LockedUsers,
    int TotalSavedEvidence,
    int NeedsReviewCount,
    int ReviewedCount,
    int DismissedCount,
    int HighSeverityCount,
    int LegacyImportBatchesCount,
    int LegacyEvidenceRecordsCount,
    int AuditLogsCount);

public sealed record AdminUserSummaryDto(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    bool IsLockedOut,
    DateTimeOffset? LockoutEndUtc,
    int SavedEvidenceCount);

public sealed class UpdateUserRolesRequest
{
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> Roles { get; set; } = [];
}

public sealed class UpdateUserLockoutRequest
{
    public bool Locked { get; set; }
    [MaxLength(300)]
    public string? Reason { get; set; }
}

public sealed class AdminModerateEvidenceRequest
{
    [Required]
    public string ReviewStatus { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorEmail,
    string Action,
    string EntityType,
    string EntityId,
    string Summary,
    string? MetadataJson,
    DateTime CreatedAtUtc);

public sealed record LegacyImportBatchDto(
    Guid Id,
    string SourceDatabaseName,
    string SourceFileSha256,
    string SourceSchemaVariant,
    int RecordsRead,
    int RecordsImported,
    int RecordsSkippedExistingId,
    int DuplicateFlaggedCount,
    string Status,
    DateTime ExecutedAtUtc);

public sealed record LegacyEvidenceRecordDto(
    Guid Id,
    Guid LegacyImportBatchId,
    Guid? LegacySecondaryId,
    string SourceDatabase,
    string? RawPageUrl,
    string Category,
    string IndicatorsJson,
    string Explanation,
    decimal Confidence,
    string ConfidenceLabel,
    string ReviewStatus,
    DateTimeOffset OriginalCreatedAtUtc,
    string ContentFingerprintSha256,
    Guid? PossibleDuplicateOfId,
    string DuplicateReviewStatus);

public sealed record LegacyEvidenceOverviewResponse(
    int TotalBatches,
    int TotalRecords,
    int FlaggedDuplicatesCount,
    IReadOnlyList<LegacyImportBatchDto> Batches,
    IReadOnlyList<LegacyEvidenceRecordDto> Records);
