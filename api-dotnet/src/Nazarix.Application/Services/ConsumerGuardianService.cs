using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Domain;

namespace Nazarix.Application.Services;

public interface IConsumerGuardianService
{
    Task<ConsumerGuardianSummaryResponse> GetSummaryForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);
}

public sealed class ConsumerGuardianService(ISavedEvidenceRepository repository)
    : IConsumerGuardianService
{
    private static readonly IReadOnlyList<AnalysisCapabilityDto> ReportedCapabilities =
    [
        new(
            "Owner-isolated risk alert aggregation",
            true,
            "Aggregates real persisted Evidence Studio findings for the signed-in account by category, severity, and review state."),
        new(
            "Actionable recommendation synthesis & saved history",
            true,
            "Surfaces deduplicated consumer guidance tied directly to your saved evidence and preserves review status updates with optimistic concurrency."),
        new(
            "Real-time browser extension alerts & background price watch",
            false,
            "Not available on this host: NAZARIX does not run background web-monitoring daemons or real-time browser checkout interception.")
    ];

    public async Task<ConsumerGuardianSummaryResponse> GetSummaryForOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var items = (await repository.GetAllByOwnerAsync(ownerId, cancellationToken))
            .OrderByDescending(i => i.SavedAtUtc)
            .ToList();

        var total = items.Count;
        var needsReview = items.Count(i => string.Equals(i.ReviewStatus, ReviewStatuses.NeedsReview, StringComparison.Ordinal));
        var reviewed = items.Count(i => string.Equals(i.ReviewStatus, ReviewStatuses.Reviewed, StringComparison.Ordinal));
        var dismissed = items.Count(i => string.Equals(i.ReviewStatus, ReviewStatuses.Dismissed, StringComparison.Ordinal));

        var highCount = items.Count(i => string.Equals(i.Severity, "High", StringComparison.OrdinalIgnoreCase));
        var mediumCount = items.Count(i => string.Equals(i.Severity, "Medium", StringComparison.OrdinalIgnoreCase));
        var lowCount = items.Count(i => string.Equals(i.Severity, "Low", StringComparison.OrdinalIgnoreCase));

        var activeHighCount = items.Count(i =>
            string.Equals(i.ReviewStatus, ReviewStatuses.NeedsReview, StringComparison.Ordinal) &&
            string.Equals(i.Severity, "High", StringComparison.OrdinalIgnoreCase));

        var riskPosture = total == 0
            ? "No Saved Evidence"
            : activeHighCount > 0
                ? "Elevated Attention"
                : needsReview > 0
                    ? "Moderate Attention"
                    : "Reviewed";

        var alerts = items
            .GroupBy(i => i.Category, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var groupItems = group.ToList();
                var openCount = groupItems.Count(i => i.ReviewStatus == ReviewStatuses.NeedsReview);
                var groupReviewed = groupItems.Count(i => i.ReviewStatus == ReviewStatuses.Reviewed);
                var groupDismissed = groupItems.Count(i => i.ReviewStatus == ReviewStatuses.Dismissed);
                var highestSeverity = ResolveHighestSeverity(groupItems);
                var latest = groupItems.Max(i => i.SavedAtUtc);
                var recommendation = groupItems
                    .OrderByDescending(i => i.ReviewStatus == ReviewStatuses.NeedsReview)
                    .ThenByDescending(i => SeverityRank(i.Severity))
                    .Select(i => i.Recommendation)
                    .First();

                var summary = openCount > 0
                    ? $"{openCount} unreviewed finding(s) out of {groupItems.Count} saved signal(s) require attention."
                    : $"All {groupItems.Count} saved signal(s) in this category have been triaged.";

                return new GuardianAlertDto(
                    AlertId: $"GRD-{group.First().RuleId}",
                    Category: group.First().Category,
                    HighestSeverity: highestSeverity,
                    TotalCount: groupItems.Count,
                    NeedsReviewCount: openCount,
                    ReviewedCount: groupReviewed,
                    DismissedCount: groupDismissed,
                    RiskSummary: summary,
                    RecommendedAction: recommendation,
                    LatestObservedUtc: latest);
            })
            .OrderByDescending(a => a.NeedsReviewCount > 0)
            .ThenByDescending(a => SeverityRank(a.HighestSeverity))
            .ThenByDescending(a => a.LatestObservedUtc)
            .ToList();

        var recommendations = items
            .GroupBy(i => new { i.Category, i.Recommendation })
            .Select(g =>
            {
                var groupItems = g.ToList();
                var highest = ResolveHighestSeverity(groupItems);
                var hasOpen = groupItems.Any(i => i.ReviewStatus == ReviewStatuses.NeedsReview);
                return new GuardianRecommendationDto(
                    Category: g.Key.Category,
                    Priority: hasOpen ? highest : "Low",
                    Action: g.Key.Recommendation,
                    RelatedFindingsCount: groupItems.Count);
            })
            .OrderByDescending(r => SeverityRank(r.Priority))
            .ThenByDescending(r => r.RelatedFindingsCount)
            .ToList();

        var history = items.Select(SavedEvidenceDto.FromEntity).ToList();

        return new ConsumerGuardianSummaryResponse(
            RiskPosture: riskPosture,
            TotalSavedFindings: total,
            NeedsReviewCount: needsReview,
            ReviewedCount: reviewed,
            DismissedCount: dismissed,
            HighSeverityCount: highCount,
            MediumSeverityCount: mediumCount,
            LowSeverityCount: lowCount,
            Alerts: alerts,
            Recommendations: recommendations,
            History: history,
            Capabilities: ReportedCapabilities,
            Disclaimer: "Consumer Guardian alerts and recommendations reflect only your saved Evidence Studio records and do not perform live background store monitoring.");
    }

    private static string ResolveHighestSeverity(IEnumerable<SavedEvidence> items)
        => items
            .OrderByDescending(i => SeverityRank(i.Severity))
            .Select(i => i.Severity)
            .FirstOrDefault() ?? "Low";

    private static int SeverityRank(string severity) => severity.ToUpperInvariant() switch
    {
        "HIGH" => 3,
        "MEDIUM" => 2,
        _ => 1
    };
}
