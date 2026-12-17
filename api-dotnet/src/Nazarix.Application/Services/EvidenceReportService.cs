using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Domain;

namespace Nazarix.Application.Services;

public interface IEvidenceReportService
{
    Task<GeneratedPdfReport> GeneratePdfAsync(
        Guid ownerId,
        string? ownerLabel,
        GenerateEvidenceReportRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class EvidenceReportService(
    ISavedEvidenceRepository repository,
    IEthicalMirrorService ethicalMirrorService,
    IEvidencePdfReportGenerator pdfGenerator)
    : IEvidenceReportService
{
    private static readonly HashSet<string> AllowedLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "en",
        "hi",
        "bilingual"
    };

    private static readonly string[] CanonicalSeverities = ["High", "Medium", "Low"];

    public async Task<GeneratedPdfReport> GeneratePdfAsync(
        Guid ownerId,
        string? ownerLabel,
        GenerateEvidenceReportRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var language = string.IsNullOrWhiteSpace(request.Language)
            ? "en"
            : request.Language.Trim().ToLowerInvariant();

        if (!AllowedLanguages.Contains(language))
        {
            throw new DomainValidationException("Report language must be 'en', 'hi', or 'bilingual'.");
        }

        string? normalizedReviewFilter = null;
        if (!string.IsNullOrWhiteSpace(request.ReviewStatusFilter))
        {
            var rawStatus = request.ReviewStatusFilter.Trim();
            if (!ReviewStatuses.IsValid(rawStatus))
            {
                throw new DomainValidationException("ReviewStatusFilter must be Needs Review, Reviewed, or Dismissed.");
            }

            normalizedReviewFilter = ReviewStatuses.NormalizeOrDefault(rawStatus);
        }

        string? normalizedSeverityFilter = null;
        if (!string.IsNullOrWhiteSpace(request.SeverityFilter))
        {
            var rawSeverity = request.SeverityFilter.Trim();
            normalizedSeverityFilter = CanonicalSeverities.FirstOrDefault(
                s => string.Equals(s, rawSeverity, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainValidationException("SeverityFilter must be High, Medium, or Low.");
        }

        string? normalizedPageUrl = null;
        if (!string.IsNullOrWhiteSpace(request.PageUrl))
        {
            normalizedPageUrl = request.PageUrl.Trim();
            if (!Uri.TryCreate(normalizedPageUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new DomainValidationException("Page URL must be a valid http:// or https:// address.");
            }
        }

        var ownerRecords = (await repository.GetAllByOwnerAsync(ownerId, cancellationToken))
            .OrderByDescending(r => r.SavedAtUtc)
            .ToList();

        if (ownerRecords.Count == 0)
        {
            throw new DomainValidationException("No saved evidence records exist for this account to include in a PDF report.");
        }

        IEnumerable<SavedEvidence> query = ownerRecords;

        if (normalizedReviewFilter is not null)
        {
            query = query.Where(r => string.Equals(r.ReviewStatus, normalizedReviewFilter, StringComparison.Ordinal));
        }

        if (normalizedSeverityFilter is not null)
        {
            query = query.Where(r => string.Equals(r.Severity, normalizedSeverityFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (request.EvidenceIds is { Count: > 0 })
        {
            var selectedIds = request.EvidenceIds.ToHashSet();
            query = query.Where(r => selectedIds.Contains(r.Id));
        }

        var filtered = query.ToList();
        if (filtered.Count == 0)
        {
            throw new DomainValidationException("No saved evidence records match the selected report filters.");
        }

        EthicalMirrorAssessmentResponse? clarity = null;
        if (request.ClarityAssessment is not null)
        {
            clarity = await ethicalMirrorService.AssessAsync(request.ClarityAssessment, ownerId, cancellationToken);
        }

        var merchantName = !string.IsNullOrWhiteSpace(request.MerchantName)
            ? request.MerchantName.Trim()
            : clarity?.MerchantName;

        var reportUrl = normalizedPageUrl ?? clarity?.PageUrl;

        var defaultTitle = language switch
        {
            "hi" => "NAZARIX साक्ष्य एवं शिकायत रिपोर्ट",
            "bilingual" => "NAZARIX Evidence & Complaint Report / साक्ष्य एवं शिकायत रिपोर्ट",
            _ => "NAZARIX Evidence & Complaint Report"
        };

        var title = string.IsNullOrWhiteSpace(request.ComplaintTitle)
            ? defaultTitle
            : request.ComplaintTitle.Trim();

        var dtos = filtered.Select(SavedEvidenceDto.FromEntity).ToList();
        var model = new EvidenceReportDocumentModel(
            GeneratedAtUtc: DateTime.UtcNow,
            Language: language,
            ReportTitle: title,
            OwnerLabel: string.IsNullOrWhiteSpace(ownerLabel) ? ownerId.ToString("D") : ownerLabel.Trim(),
            MerchantName: merchantName,
            PageUrl: reportUrl,
            AppliedReviewStatusFilter: normalizedReviewFilter,
            AppliedSeverityFilter: normalizedSeverityFilter,
            TotalOwnerSavedRecords: ownerRecords.Count,
            IncludedRecordsCount: dtos.Count,
            HighSeverityCount: dtos.Count(d => string.Equals(d.Severity, "High", StringComparison.OrdinalIgnoreCase)),
            MediumSeverityCount: dtos.Count(d => string.Equals(d.Severity, "Medium", StringComparison.OrdinalIgnoreCase)),
            LowSeverityCount: dtos.Count(d => string.Equals(d.Severity, "Low", StringComparison.OrdinalIgnoreCase)),
            ClarityAssessment: clarity,
            Records: dtos,
            Disclaimer: language == "hi"
                ? "यह रिपोर्ट उपयोगकर्ता द्वारा सहेजे गए नियम-आधारित साक्ष्य और (यदि मूल्यांकित किया गया हो तो) निर्णय स्पष्टता स्कोर का सारांश है। यह कानूनी निर्णय या स्वचालित प्रमाण नहीं है।"
                : "This report summarizes user-saved rule-based indicators and (when evaluated) Decision Clarity criteria. Findings are informational and not legal verdicts.");

        var pdfBytes = pdfGenerator.Generate(model);
        var stamp = model.GeneratedAtUtc.ToString("yyyyMMdd-HHmmss");
        var fileName = $"nazarix-evidence-report-{language}-{stamp}.pdf";

        return new GeneratedPdfReport(pdfBytes, fileName);
    }
}
