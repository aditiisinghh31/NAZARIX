using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed record VisualTruthAnalyzeInput(
    string FileName,
    string ContentType,
    byte[] Content,
    string? PageUrl = null,
    string? PromotionalText = null);

public sealed record VisualTruthImageMetadataDto(
    string FileName,
    string DetectedFormat,
    string ContentType,
    long FileSizeBytes,
    string Sha256,
    int? Width,
    int? Height,
    bool HasEmbeddedMetadata,
    string ResolutionAssessment);

public sealed record DetectedSignalDto(
    string EvidenceId,
    string RuleId,
    string Category,
    string Severity,
    string Evidence,
    string Context,
    int SourceStart,
    int SourceEnd,
    string Explanation,
    string Recommendation);

public sealed record VisualTruthAnalysisResponse(
    bool Validated,
    VisualTruthImageMetadataDto Image,
    IReadOnlyList<DetectedSignalDto> Findings,
    IReadOnlyList<string> WorkflowNotes,
    IReadOnlyList<AnalysisCapabilityDto> Capabilities,
    string Disclaimer,
    string? ExtractedOcrText = null);
