namespace Nazarix.Domain;

public static class DuplicateReviewStatuses
{
    public const string None = "None";
    public const string FlaggedForReview = "FlaggedForReview";
    public const string ConfirmedDistinct = "ConfirmedDistinct";
    public const string ConfirmedDuplicate = "ConfirmedDuplicate";
}

/// <summary>
/// Preserves original SQLite prototype records with verbatim IDs, timestamps, and raw metadata.
/// </summary>
public sealed class LegacyEvidenceRecord
{
    private LegacyEvidenceRecord() { }

    public LegacyEvidenceRecord(
        Guid id,
        Guid legacyImportBatchId,
        Guid? legacySecondaryId,
        string sourceDatabase,
        string? rawPageUrl,
        string category,
        string indicatorsJson,
        string explanation,
        decimal confidence,
        string confidenceLabel,
        string reviewStatus,
        DateTimeOffset originalCreatedAtUtc,
        string rawDetailsJson,
        string contentFingerprintSha256,
        Guid? possibleDuplicateOfId = null,
        string duplicateReviewStatus = DuplicateReviewStatuses.None)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Original record ID is required.", nameof(id));

        if (legacyImportBatchId == Guid.Empty)
            throw new ArgumentException("Import batch ID is required.", nameof(legacyImportBatchId));

        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));

        Id = id;
        LegacyImportBatchId = legacyImportBatchId;
        LegacySecondaryId = legacySecondaryId;
        SourceDatabase = sourceDatabase.Trim();
        RawPageUrl = string.IsNullOrWhiteSpace(rawPageUrl) ? null : rawPageUrl.Trim();
        Category = category.Trim();
        IndicatorsJson = indicatorsJson;
        Explanation = explanation;
        Confidence = confidence;
        ConfidenceLabel = confidenceLabel;
        ReviewStatus = ReviewStatuses.NormalizeOrDefault(reviewStatus);
        OriginalCreatedAtUtc = originalCreatedAtUtc;
        RawDetailsJson = rawDetailsJson;
        ContentFingerprintSha256 = contentFingerprintSha256;
        PossibleDuplicateOfId = possibleDuplicateOfId;
        DuplicateReviewStatus = duplicateReviewStatus;
    }

    public Guid Id { get; private set; }
    public Guid LegacyImportBatchId { get; private set; }
    public Guid? LegacySecondaryId { get; private set; }
    public string SourceDatabase { get; private set; } = string.Empty;
    public string? RawPageUrl { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string IndicatorsJson { get; private set; } = "[]";
    public string Explanation { get; private set; } = string.Empty;
    public decimal Confidence { get; private set; }
    public string ConfidenceLabel { get; private set; } = string.Empty;
    public string ReviewStatus { get; private set; } = ReviewStatuses.NeedsReview;
    public DateTimeOffset OriginalCreatedAtUtc { get; private set; }
    public string RawDetailsJson { get; private set; } = "{}";
    public string ContentFingerprintSha256 { get; private set; } = string.Empty;
    public Guid? PossibleDuplicateOfId { get; private set; }
    public string DuplicateReviewStatus { get; private set; } = DuplicateReviewStatuses.None;

    public LegacyImportBatch? Batch { get; private set; }
}
