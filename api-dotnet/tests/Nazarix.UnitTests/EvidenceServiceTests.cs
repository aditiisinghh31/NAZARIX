using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;
using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class EvidenceServiceTests
{
    private static readonly Guid OwnerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OwnerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task CreateAsync_PersistsEntityWithOwnerIdNormalizedFieldsAndDefaults()
    {
        var repo = new InMemoryEvidenceRepository();
        var service = new EvidenceService(repo);

        var created = await service.CreateAsync(
            OwnerA,
            new CreateSavedEvidenceRequest
            {
                EvidenceId = "EV-CHG-001-12",
                RuleId = "CHG-001",
                Category = "Hidden or additional charges",
                Severity = "high",
                Evidence = "convenience fee",
                Context = "A convenience fee applies at checkout.",
                SourceStart = 12,
                SourceEnd = 27,
                Explanation = "Extra fee.",
                Recommendation = "Check total.",
                PageUrl = "https://store.example/checkout"
            });

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(OwnerA, created.OwnerId);
        Assert.Equal("High", created.Severity);
        Assert.Equal("https://store.example/checkout", created.PageUrl);
        Assert.Equal(ReviewStatuses.NeedsReview, created.ReviewStatus);

        var listA = await service.GetAllForOwnerAsync(OwnerA);
        Assert.Equal(1, listA.TotalRecords);

        var listB = await service.GetAllForOwnerAsync(OwnerB);
        Assert.Equal(0, listB.TotalRecords);
    }

    [Fact]
    public async Task OwnerIsolation_OtherOwnerCannotReadReviewOrDeleteRecord()
    {
        var repo = new InMemoryEvidenceRepository();
        var service = new EvidenceService(repo);

        var createdA = await service.CreateAsync(OwnerA, SampleRequest("EV-A"));
        await service.CreateAsync(OwnerB, SampleRequest("EV-B"));

        var getForbidden = await service.GetByIdForOwnerAsync(createdA.Id, OwnerB);
        Assert.Equal(EvidenceAccessStatus.Forbidden, getForbidden.Status);

        var patchForbidden = await service.UpdateReviewStatusForOwnerAsync(
            createdA.Id,
            OwnerB,
            new UpdateEvidenceReviewRequest { ReviewStatus = ReviewStatuses.Reviewed });
        Assert.Equal(EvidenceAccessStatus.Forbidden, patchForbidden.Status);

        var deleteForbidden = await service.DeleteForOwnerAsync(createdA.Id, OwnerB);
        Assert.Equal(EvidenceAccessStatus.Forbidden, deleteForbidden);

        var clearedB = await service.DeleteAllForOwnerAsync(OwnerB);
        Assert.Equal(1, clearedB);
        Assert.Equal(1, (await service.GetAllForOwnerAsync(OwnerA)).TotalRecords);
    }

    [Fact]
    public async Task UpdateReviewStatusForOwnerAsync_ExistingOwnerRecord_UpdatesStatus()
    {
        var repo = new InMemoryEvidenceRepository();
        var service = new EvidenceService(repo);

        var created = await service.CreateAsync(OwnerA, SampleRequest("EV-URG-001-0"));

        var updated = await service.UpdateReviewStatusForOwnerAsync(
            created.Id,
            OwnerA,
            new UpdateEvidenceReviewRequest { ReviewStatus = ReviewStatuses.Reviewed });

        Assert.Equal(EvidenceAccessStatus.Success, updated.Status);
        Assert.NotNull(updated.Value);
        Assert.Equal(ReviewStatuses.Reviewed, updated.Value.ReviewStatus);
    }

    [Fact]
    public async Task UpdateReviewStatusForOwnerAsync_MissingRecord_ReturnsNotFound()
    {
        var repo = new InMemoryEvidenceRepository();
        var service = new EvidenceService(repo);

        var updated = await service.UpdateReviewStatusForOwnerAsync(
            Guid.NewGuid(),
            OwnerA,
            new UpdateEvidenceReviewRequest { ReviewStatus = ReviewStatuses.Dismissed });

        Assert.Equal(EvidenceAccessStatus.NotFound, updated.Status);
        Assert.Null(updated.Value);
    }

    [Fact]
    public async Task UpdateReviewStatusForOwnerAsync_StaleRowVersion_ReturnsConflict()
    {
        var repo = new InMemoryEvidenceRepository();
        var service = new EvidenceService(repo);

        var created = await service.CreateAsync(OwnerA, SampleRequest("EV-CON-001"));
        Assert.NotNull(created.RowVersion);

        var firstUpdate = await service.UpdateReviewStatusForOwnerAsync(
            created.Id,
            OwnerA,
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Reviewed,
                RowVersion = created.RowVersion
            });

        Assert.Equal(EvidenceAccessStatus.Success, firstUpdate.Status);
        Assert.NotEqual(created.RowVersion, firstUpdate.Value!.RowVersion);

        var staleUpdate = await service.UpdateReviewStatusForOwnerAsync(
            created.Id,
            OwnerA,
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Dismissed,
                RowVersion = created.RowVersion
            });

        Assert.Equal(EvidenceAccessStatus.Conflict, staleUpdate.Status);
        Assert.Null(staleUpdate.Value);
    }

    private static CreateSavedEvidenceRequest SampleRequest(string evidenceId) => new()
    {
        EvidenceId = evidenceId,
        RuleId = "URG-001",
        Category = "Urgency pressure",
        Severity = "Medium",
        Evidence = "Hurry",
        Context = "Hurry!",
        SourceStart = 0,
        SourceEnd = 5,
        Explanation = "Urgency.",
        Recommendation = "Compare."
    };

    private sealed class InMemoryEvidenceRepository : ISavedEvidenceRepository
    {
        private readonly List<SavedEvidence> _items = [];
        private ulong _versionCounter = 1;

        public Task AddAsync(SavedEvidence evidence, CancellationToken cancellationToken = default)
        {
            evidence.SetRowVersion(BitConverter.GetBytes(_versionCounter++));
            _items.Add(evidence);
            return Task.CompletedTask;
        }

        public Task<SavedEvidence?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<SavedEvidence>> GetAllByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedEvidence>>(
                _items.Where(x => x.OwnerId == ownerId).OrderByDescending(x => x.SavedAtUtc).ToList());

        public Task<IReadOnlyList<SavedEvidence>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedEvidence>>(
                _items.OrderByDescending(x => x.SavedAtUtc).ToList());

        public Task UpdateAsync(
            SavedEvidence evidence,
            byte[]? expectedRowVersion = null,
            CancellationToken cancellationToken = default)
        {
            if (expectedRowVersion is not null && !evidence.RowVersion.AsSpan().SequenceEqual(expectedRowVersion))
            {
                throw new ConcurrencyConflictException();
            }

            evidence.SetRowVersion(BitConverter.GetBytes(_versionCounter++));
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var removed = _items.RemoveAll(x => x.Id == id) > 0;
            return Task.FromResult(removed);
        }

        public Task<int> DeleteAllByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default)
        {
            var removed = _items.RemoveAll(x => x.OwnerId == ownerId);
            return Task.FromResult(removed);
        }
    }
}
