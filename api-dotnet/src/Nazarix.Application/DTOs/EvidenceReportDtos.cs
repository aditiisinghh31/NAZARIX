using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed class GenerateEvidenceReportRequest
{
    [RegularExpression("^(en|hi|bilingual)$", ErrorMessage = "Language must be 'en', 'hi', or 'bilingual'.")]
    public string Language { get; init; } = "en";

    [StringLength(40)]
    public string? ReviewStatusFilter { get; init; }

    [StringLength(20)]
    public string? SeverityFilter { get; init; }

    public IReadOnlyList<Guid>? EvidenceIds { get; init; }

    [StringLength(160)]
    public string? ComplaintTitle { get; init; }

    [StringLength(120)]
    public string? MerchantName { get; init; }

    [StringLength(2048)]
    public string? PageUrl { get; init; }

    public AssessMerchantRequest? ClarityAssessment { get; init; }
}

public sealed record EvidenceReportDocumentModel(
    DateTime GeneratedAtUtc,
    string Language,
    string ReportTitle,
    string OwnerLabel,
    string? MerchantName,
    string? PageUrl,
    string? AppliedReviewStatusFilter,
    string? AppliedSeverityFilter,
    int TotalOwnerSavedRecords,
    int IncludedRecordsCount,
    int HighSeverityCount,
    int MediumSeverityCount,
    int LowSeverityCount,
    EthicalMirrorAssessmentResponse? ClarityAssessment,
    IReadOnlyList<SavedEvidenceDto> Records,
    string Disclaimer);

public sealed record GeneratedPdfReport(
    byte[] Content,
    string FileName,
    string ContentType = "application/pdf");
