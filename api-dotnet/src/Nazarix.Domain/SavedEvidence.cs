namespace Nazarix.Domain;

/// <summary>
/// Persisted dark-pattern evidence record captured from a scan and owned by a user.
/// </summary>
public sealed class SavedEvidence
{
    private SavedEvidence() { }

    public SavedEvidence(
        Guid ownerId,
        string evidenceId,
        string ruleId,
        string category,
        string severity,
        string evidence,
        string context,
        int sourceStart,
        int sourceEnd,
        string explanation,
        string recommendation,
        string? pageUrl = null,
        string? reviewStatus = null)
    {
        if (ownerId == Guid.Empty)
            throw new ArgumentException("Owner ID is required.", nameof(ownerId));

        if (string.IsNullOrWhiteSpace(evidenceId))
            throw new ArgumentException("Evidence ID is required.", nameof(evidenceId));

        if (string.IsNullOrWhiteSpace(ruleId))
            throw new ArgumentException("Rule ID is required.", nameof(ruleId));

        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));

        if (string.IsNullOrWhiteSpace(severity))
            throw new ArgumentException("Severity is required.", nameof(severity));

        if (string.IsNullOrWhiteSpace(evidence))
            throw new ArgumentException("Evidence text is required.", nameof(evidence));

        if (sourceStart < 0 || sourceEnd <= sourceStart)
            throw new ArgumentOutOfRangeException(nameof(sourceEnd));

        if (string.IsNullOrWhiteSpace(explanation))
            throw new ArgumentException("Explanation is required.", nameof(explanation));

        if (string.IsNullOrWhiteSpace(recommendation))
            throw new ArgumentException("Recommendation is required.", nameof(recommendation));

        Id = Guid.NewGuid();
        OwnerId = ownerId;
        EvidenceId = evidenceId.Trim();
        RuleId = ruleId.Trim();
        Category = category.Trim();
        Severity = severity.Trim();
        Evidence = evidence;
        Context = context ?? string.Empty;
        SourceStart = sourceStart;
        SourceEnd = sourceEnd;
        Explanation = explanation.Trim();
        Recommendation = recommendation.Trim();
        PageUrl = NormalizePageUrl(pageUrl);
        ReviewStatus = ReviewStatuses.NormalizeOrDefault(reviewStatus);
        SavedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string EvidenceId { get; private set; } = string.Empty;
    public string RuleId { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string Severity { get; private set; } = string.Empty;
    public string Evidence { get; private set; } = string.Empty;
    public string Context { get; private set; } = string.Empty;
    public int SourceStart { get; private set; }
    public int SourceEnd { get; private set; }
    public string Explanation { get; private set; } = string.Empty;
    public string Recommendation { get; private set; } = string.Empty;
    public string? PageUrl { get; private set; }
    public string ReviewStatus { get; private set; } = ReviewStatuses.NeedsReview;
    public DateTime SavedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void UpdateReviewStatus(string reviewStatus)
    {
        ReviewStatus = ReviewStatuses.NormalizeOrDefault(reviewStatus);
    }

    public void SetRowVersion(byte[] rowVersion)
    {
        ArgumentNullException.ThrowIfNull(rowVersion);
        RowVersion = rowVersion.ToArray();
    }

    private static string? NormalizePageUrl(string? pageUrl)
    {
        if (string.IsNullOrWhiteSpace(pageUrl))
            return null;

        return pageUrl.Trim();
    }
}
