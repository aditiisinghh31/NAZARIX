using System.ComponentModel.DataAnnotations;
using Nazarix.Domain;

namespace Nazarix.Application.DTOs;

public sealed class UpdateEvidenceReviewRequest : IValidatableObject
{
    [Required]
    [StringLength(30, MinimumLength = 1)]
    public string ReviewStatus { get; set; } = string.Empty;

    [StringLength(64)]
    public string? RowVersion { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(ReviewStatus)
            && !ReviewStatuses.Allowed.Contains(
                ReviewStatus.Trim(),
                StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"ReviewStatus must be one of: {string.Join(", ", ReviewStatuses.Allowed)}.",
                [nameof(ReviewStatus)]);
        }

        if (!string.IsNullOrWhiteSpace(RowVersion))
        {
            var trimmed = RowVersion.Trim();
            Span<byte> buffer = stackalloc byte[48];
            if (trimmed.Length > 64 || !Convert.TryFromBase64String(trimmed, buffer, out var bytesWritten))
            {
                yield return new ValidationResult(
                    "RowVersion must be a valid Base64 string.",
                    [nameof(RowVersion)]);
            }
            else if (bytesWritten != 8)
            {
                yield return new ValidationResult(
                    "RowVersion must decode to an 8-byte SQL Server rowversion token.",
                    [nameof(RowVersion)]);
            }
        }
    }
}
