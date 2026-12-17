using Moq;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;
using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class EvidenceServiceMoqTests
{
    private static readonly Guid OwnerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OwnerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task CreateAsync_InvokesRepositoryAddAsyncWithMappedEntity()
    {
        var repoMock = new Mock<ISavedEvidenceRepository>(MockBehavior.Strict);
        SavedEvidence? captured = null;

        repoMock
            .Setup(r => r.AddAsync(It.IsAny<SavedEvidence>(), It.IsAny<CancellationToken>()))
            .Callback<SavedEvidence, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        var service = new EvidenceService(repoMock.Object);

        var result = await service.CreateAsync(
            OwnerA,
            new CreateSavedEvidenceRequest
            {
                EvidenceId = "EV-MOQ-1",
                RuleId = "URG-001",
                Category = "Urgency pressure",
                Severity = "medium",
                Evidence = "Hurry",
                Context = "Hurry now!",
                SourceStart = 0,
                SourceEnd = 5,
                Explanation = "Pressure wording.",
                Recommendation = "Verify deadline.",
                PageUrl = "https://example.com/p"
            });

        Assert.NotNull(captured);
        Assert.Equal(OwnerA, captured.OwnerId);
        Assert.Equal("Medium", result.Severity);
        repoMock.Verify(
            r => r.AddAsync(It.Is<SavedEvidence>(e => e.OwnerId == OwnerA && e.EvidenceId == "EV-MOQ-1"), It.IsAny<CancellationToken>()),
            Times.Once);
        repoMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateReviewStatusForOwnerAsync_PassesExpectedRowVersionAndHandlesConflict()
    {
        var entity = new SavedEvidence(
            OwnerA, "EV-1", "URG-001", "Urgency pressure", "Medium",
            "Hurry", "Hurry!", 0, 5, "Exp", "Rec");
        var expectedToken = new byte[] { 0, 0, 0, 0, 0, 0, 0, 42 };
        byte[]? capturedToken = null;

        var repoMock = new Mock<ISavedEvidenceRepository>();
        repoMock
            .Setup(r => r.GetByIdAsync(entity.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);
        repoMock
            .Setup(r => r.UpdateAsync(entity, It.IsAny<byte[]?>(), It.IsAny<CancellationToken>()))
            .Callback<SavedEvidence, byte[]?, CancellationToken>((_, token, _) => capturedToken = token)
            .ThrowsAsync(new ConcurrencyConflictException());

        var service = new EvidenceService(repoMock.Object);

        var result = await service.UpdateReviewStatusForOwnerAsync(
            entity.Id,
            OwnerA,
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Reviewed,
                RowVersion = Convert.ToBase64String(expectedToken)
            });

        Assert.Equal(EvidenceAccessStatus.Conflict, result.Status);
        Assert.NotNull(capturedToken);
        Assert.True(expectedToken.SequenceEqual(capturedToken));
        repoMock.Verify(r => r.UpdateAsync(entity, It.IsAny<byte[]?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteForOwnerAsync_BlocksCrossOwnerWithoutCallingDelete()
    {
        var entity = new SavedEvidence(
            OwnerA, "EV-2", "SCA-001", "Scarcity pressure", "Medium",
            "Only 2 left", "Only 2 left!", 0, 11, "Exp", "Rec");

        var repoMock = new Mock<ISavedEvidenceRepository>();
        repoMock
            .Setup(r => r.GetByIdAsync(entity.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        var service = new EvidenceService(repoMock.Object);

        var forbidden = await service.DeleteForOwnerAsync(entity.Id, OwnerB);
        Assert.Equal(EvidenceAccessStatus.Forbidden, forbidden);
        repoMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllForAuditAsync_ReturnsAllMappedRecordsAndValidatesReviewStatusHelpers()
    {
        var entity = new SavedEvidence(
            OwnerA, "EV-3", "CHG-001", "Hidden charges", "High",
            "fee", "extra fee", 0, 3, "Exp", "Rec");

        var repoMock = new Mock<ISavedEvidenceRepository>();
        repoMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([entity]);

        var service = new EvidenceService(repoMock.Object);
        var audit = await service.GetAllForAuditAsync();

        Assert.Equal(1, audit.TotalRecords);
        Assert.True(ReviewStatuses.IsValid(ReviewStatuses.NeedsReview));
        Assert.False(ReviewStatuses.IsValid("Unknown"));
    }
}
