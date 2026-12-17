using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class SavedEvidenceTests
{
    private static readonly Guid DefaultOwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static SavedEvidence CreateValid(
        Guid? ownerId = null,
        string? pageUrl = "https://example.com/item",
        string? reviewStatus = null) =>
        new(
            ownerId: ownerId ?? DefaultOwnerId,
            evidenceId: "EV-URG-001-0",
            ruleId: "URG-001",
            category: "Urgency pressure",
            severity: "Medium",
            evidence: "Hurry",
            context: "Hurry! Only 2 left.",
            sourceStart: 0,
            sourceEnd: 5,
            explanation: "Time pressure language.",
            recommendation: "Verify the offer deadline.",
            pageUrl: pageUrl,
            reviewStatus: reviewStatus);

    [Fact]
    public void Constructor_ValidInputs_InitializesDefaultsOwnerAndTrimsFields()
    {
        var entity = CreateValid(pageUrl: "  https://shop.example/p/1  ");

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(DefaultOwnerId, entity.OwnerId);
        Assert.Equal("EV-URG-001-0", entity.EvidenceId);
        Assert.Equal("https://shop.example/p/1", entity.PageUrl);
        Assert.Equal(ReviewStatuses.NeedsReview, entity.ReviewStatus);
        Assert.True(entity.SavedAtUtc <= DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Constructor_EmptyOwnerId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => CreateValid(ownerId: Guid.Empty));
    }

    [Fact]
    public void Constructor_WhitespacePageUrl_NormalizesToNull()
    {
        var entity = CreateValid(pageUrl: "   ");

        Assert.Null(entity.PageUrl);
    }

    [Fact]
    public void Constructor_InvalidSourceRange_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SavedEvidence(
                DefaultOwnerId,
                "EV-URG-001-5",
                "URG-001",
                "Urgency pressure",
                "Medium",
                "Hurry",
                "Hurry",
                sourceStart: 5,
                sourceEnd: 5,
                explanation: "Explanation",
                recommendation: "Recommendation"));
    }

    [Theory]
    [InlineData("", "URG-001", "Hurry")]
    [InlineData("EV-1", "", "Hurry")]
    [InlineData("EV-1", "URG-001", "")]
    public void Constructor_MissingRequiredStrings_ThrowsArgumentException(
        string evidenceId,
        string ruleId,
        string evidence)
    {
        Assert.Throws<ArgumentException>(() =>
            new SavedEvidence(
                DefaultOwnerId,
                evidenceId,
                ruleId,
                "Urgency pressure",
                "Medium",
                evidence,
                "Context",
                0,
                5,
                "Explanation",
                "Recommendation"));
    }

    [Fact]
    public void Constructor_InvalidReviewStatus_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => CreateValid(reviewStatus: "InvalidStatus"));
    }

    [Theory]
    [InlineData("reviewed", ReviewStatuses.Reviewed)]
    [InlineData("Dismissed", ReviewStatuses.Dismissed)]
    [InlineData("needs review", ReviewStatuses.NeedsReview)]
    public void UpdateReviewStatus_ValidValues_NormalizesAndUpdates(
        string input,
        string expected)
    {
        var entity = CreateValid();

        entity.UpdateReviewStatus(input);

        Assert.Equal(expected, entity.ReviewStatus);
    }

    [Fact]
    public void UpdateReviewStatus_InvalidValue_ThrowsArgumentException()
    {
        var entity = CreateValid();

        Assert.Throws<ArgumentException>(() => entity.UpdateReviewStatus("Approved"));
    }
}
