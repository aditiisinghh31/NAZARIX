using System.ComponentModel.DataAnnotations;
using Nazarix.Domain;

namespace Nazarix.Application.DTOs;

public sealed class CreateSavedEvidenceRequest : IValidatableObject
{
    private static readonly string[] AllowedSeverities = ["High", "Medium", "Low"];

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string EvidenceId { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string RuleId { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [StringLength(30, MinimumLength = 1)]
    public string Severity { get; set; } = string.Empty;

    [Required]
    [StringLength(5000, MinimumLength = 1)]
    public string Evidence { get; set; } = string.Empty;

    [StringLength(5000)]
    public string? Context { get; set; }

    [Range(0, int.MaxValue)]
    public int SourceStart { get; set; }

    [Range(1, int.MaxValue)]
    public int SourceEnd { get; set; }

    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Explanation { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Recommendation { get; set; } = string.Empty;

    [StringLength(2048)]
    public string? PageUrl { get; set; }

    [StringLength(30)]
    public string? ReviewStatus { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SourceEnd <= SourceStart)
        {
            yield return new ValidationResult(
                "SourceEnd must be greater than SourceStart.",
                [nameof(SourceEnd)]);
        }

        if (!string.IsNullOrWhiteSpace(Severity)
            && !AllowedSeverities.Contains(Severity.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"Severity must be one of: {string.Join(", ", AllowedSeverities)}.",
                [nameof(Severity)]);
        }

        if (!string.IsNullOrWhiteSpace(PageUrl))
        {
            var trimmedUrl = PageUrl.Trim();
            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                yield return new ValidationResult(
                    "PageUrl must be a valid http or https URL.",
                    [nameof(PageUrl)]);
            }
            else if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                yield return new ValidationResult(
                    "PageUrl must not contain embedded credentials.",
                    [nameof(PageUrl)]);
            }
        }

        if (!string.IsNullOrWhiteSpace(ReviewStatus)
            && !ReviewStatuses.Allowed.Contains(
                ReviewStatus.Trim(),
                StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"ReviewStatus must be one of: {string.Join(", ", ReviewStatuses.Allowed)}.",
                [nameof(ReviewStatus)]);
        }
    }
}
