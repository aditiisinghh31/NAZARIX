namespace Nazarix.Domain;

/// <summary>
/// Canonical review workflow statuses for saved evidence records.
/// </summary>
public static class ReviewStatuses
{
    public const string NeedsReview = "Needs Review";
    public const string Reviewed = "Reviewed";
    public const string Dismissed = "Dismissed";

    public static readonly IReadOnlyList<string> Allowed =
    [
        NeedsReview,
        Reviewed,
        Dismissed
    ];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status)
        && Allowed.Contains(status, StringComparer.Ordinal);

    public static string NormalizeOrDefault(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return NeedsReview;

        var match = Allowed.FirstOrDefault(
            allowed => string.Equals(allowed, status.Trim(), StringComparison.OrdinalIgnoreCase));

        return match ?? throw new ArgumentException(
            $"Review status must be one of: {string.Join(", ", Allowed)}.",
            nameof(status));
    }
}
