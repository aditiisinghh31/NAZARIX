using Moq;
using Nazarix.Application.Abstractions;
using Nazarix.Application.Services;
using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class ConsumerGuardianServiceTests
{
    private readonly Mock<ISavedEvidenceRepository> _repoMock = new();
    private readonly ConsumerGuardianService _service;

    public ConsumerGuardianServiceTests()
    {
        _service = new ConsumerGuardianService(_repoMock.Object);
    }

    [Fact]
    public async Task GetSummaryForOwnerAsync_EmptyHistory_ReportsNoSavedEvidenceWithoutFabrication()
    {
        var ownerId = Guid.NewGuid();
        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var summary = await _service.GetSummaryForOwnerAsync(ownerId);

        Assert.Equal("No Saved Evidence", summary.RiskPosture);
        Assert.Equal(0, summary.TotalSavedFindings);
        Assert.Empty(summary.Alerts);
        Assert.Empty(summary.Recommendations);
        Assert.Empty(summary.History);
        Assert.Contains(summary.Capabilities, c => !c.Available);
    }

    [Fact]
    public async Task GetSummaryForOwnerAsync_MixedSavedRecords_AggregatesAlertsPostureAndRecommendations()
    {
        var ownerId = Guid.NewGuid();
        var highOpen = new SavedEvidence(
            ownerId,
            "EV-1",
            "CHG-001",
            "Hidden or additional charges",
            "High",
            "convenience fee",
            "Convenience fee applies.",
            0,
            15,
            "Adds hidden fee.",
            "Check full total.",
            "https://store.example.com/cart",
            ReviewStatuses.NeedsReview);

        var lowReviewed = new SavedEvidence(
            ownerId,
            "EV-2",
            "SOC-001",
            "Social proof pressure",
            "Low",
            "popular choice",
            "Popular choice right now.",
            0,
            14,
            "May nudge selection.",
            "Verify independent reviews.",
            "https://store.example.com/item",
            ReviewStatuses.Reviewed);

        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([highOpen, lowReviewed]);

        var summary = await _service.GetSummaryForOwnerAsync(ownerId);

        Assert.Equal("Elevated Attention", summary.RiskPosture);
        Assert.Equal(2, summary.TotalSavedFindings);
        Assert.Equal(1, summary.NeedsReviewCount);
        Assert.Equal(1, summary.ReviewedCount);
        Assert.Equal(2, summary.Alerts.Count);
        Assert.Equal("Hidden or additional charges", summary.Alerts[0].Category);
        Assert.Equal(1, summary.Alerts[0].NeedsReviewCount);
        Assert.Equal(2, summary.History.Count);
    }
}
