namespace Nazarix.Application.DTOs;

public sealed record GuardianAlertDto(
    string AlertId,
    string Category,
    string HighestSeverity,
    int TotalCount,
    int NeedsReviewCount,
    int ReviewedCount,
    int DismissedCount,
    string RiskSummary,
    string RecommendedAction,
    DateTime LatestObservedUtc);

public sealed record GuardianRecommendationDto(
    string Category,
    string Priority,
    string Action,
    int RelatedFindingsCount);

public sealed record ConsumerGuardianSummaryResponse(
    string RiskPosture,
    int TotalSavedFindings,
    int NeedsReviewCount,
    int ReviewedCount,
    int DismissedCount,
    int HighSeverityCount,
    int MediumSeverityCount,
    int LowSeverityCount,
    IReadOnlyList<GuardianAlertDto> Alerts,
    IReadOnlyList<GuardianRecommendationDto> Recommendations,
    IReadOnlyList<SavedEvidenceDto> History,
    IReadOnlyList<AnalysisCapabilityDto> Capabilities,
    string Disclaimer);
