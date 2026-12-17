using Moq;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;
using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class EthicalMirrorServiceTests
{
    private readonly Mock<ISavedEvidenceRepository> _repoMock = new();
    private readonly EthicalMirrorService _service;

    public EthicalMirrorServiceTests()
    {
        _service = new EthicalMirrorService(_repoMock.Object);
    }

    [Fact]
    public async Task AssessAsync_AllObservedWithoutViolations_ReturnsHighClarity100()
    {
        var definitions = _service.GetCriteriaDefinitions();
        var request = new AssessMerchantRequest
        {
            MerchantName = "ClearShop",
            PageUrl = "https://clearshop.example.com/item",
            Criteria = definitions
                .Select(d => new EthicalCriterionInputDto
                {
                    CriterionId = d.CriterionId,
                    Status = "Observed"
                })
                .ToList()
        };

        var result = await _service.AssessAsync(request, ownerId: null);

        Assert.Equal(100, result.DecisionClarityScore);
        Assert.Equal(100, result.VerifiedCoveragePercent);
        Assert.Equal("High Clarity", result.ClarityBand);
        Assert.Contains(result.Capabilities, c => !c.Available);
    }

    [Fact]
    public async Task AssessAsync_WithLinkedHostSavedEvidence_DeductsClarityAndSurfacesHostContext()
    {
        var ownerId = Guid.NewGuid();
        var saved = new SavedEvidence(
            ownerId,
            "EV-101",
            "CHG-001",
            "Hidden or additional charges",
            "High",
            "convenience fee",
            "Added convenience fee at checkout.",
            6,
            21,
            "Added charge",
            "Review checkout total",
            "https://merchant.example.com/checkout");

        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([saved]);

        var request = new AssessMerchantRequest
        {
            MerchantName = "Merchant Example",
            PageUrl = "https://merchant.example.com/product",
            Criteria =
            [
                new EthicalCriterionInputDto { CriterionId = "PRICE-DISCLOSURE", Status = "ViolationObserved" },
                new EthicalCriterionInputDto { CriterionId = "CANCEL-CLARITY", Status = "Observed" },
                new EthicalCriterionInputDto { CriterionId = "SYMMETRIC-CHOICE", Status = "Observed" }
            ]
        };

        var result = await _service.AssessAsync(request, ownerId);

        // CANCEL (20) + SYMMETRIC (20) - 5 for 1 open Needs Review host record = 35
        Assert.Equal(35, result.DecisionClarityScore);
        Assert.Equal(50, result.VerifiedCoveragePercent);
        Assert.Equal("Low Clarity", result.ClarityBand);
        Assert.Equal(1, result.LinkedEvidenceCount);
        Assert.Equal(1, result.ActiveHighSeverityEvidenceCount);
    }
}
