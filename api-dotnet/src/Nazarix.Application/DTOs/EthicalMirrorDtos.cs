using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed record EthicalCriterionDefinitionDto(
    string CriterionId,
    string Label,
    string Description,
    int Weight);

public sealed class EthicalCriterionInputDto
{
    [Required]
    [StringLength(40, MinimumLength = 2)]
    public string CriterionId { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Observed|Unclear|ViolationObserved|Unverified)$", ErrorMessage = "Status must be Observed, Unclear, ViolationObserved, or Unverified.")]
    public string Status { get; init; } = "Unverified";

    [StringLength(500)]
    public string? EvidenceNote { get; init; }
}

public sealed class AssessMerchantRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string MerchantName { get; init; } = string.Empty;

    [StringLength(2048)]
    public string? PageUrl { get; init; }

    [Required]
    [MinLength(1)]
    public IReadOnlyList<EthicalCriterionInputDto> Criteria { get; init; } = [];
}

public sealed record EthicalCriterionResultDto(
    string CriterionId,
    string Label,
    int Weight,
    string Status,
    int EarnedPoints,
    string Rationale,
    string? EvidenceNote);

public sealed record EthicalMirrorAssessmentResponse(
    string MerchantName,
    string? PageUrl,
    int DecisionClarityScore,
    int MaxPossibleScore,
    int VerifiedCoveragePercent,
    string ClarityBand,
    string Summary,
    int LinkedEvidenceCount,
    int ActiveHighSeverityEvidenceCount,
    IReadOnlyList<EthicalCriterionResultDto> CriteriaBreakdown,
    IReadOnlyList<string> PriorityActions,
    IReadOnlyList<AnalysisCapabilityDto> Capabilities,
    string Disclaimer);
