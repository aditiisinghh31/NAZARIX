using Microsoft.EntityFrameworkCore;
using Nazarix.Application.Abstractions;
using Nazarix.Application.Exceptions;
using Nazarix.Domain;

namespace Nazarix.Infrastructure.Persistence.Repositories;

public sealed class SavedEvidenceRepository(NazarixDbContext dbContext)
    : ISavedEvidenceRepository
{
    public async Task AddAsync(
        SavedEvidence evidence,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SavedEvidence.AddAsync(evidence, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<SavedEvidence?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.SavedEvidence
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SavedEvidence>> GetAllByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.SavedEvidence
            .AsNoTracking()
            .Where(x => x.OwnerId == ownerId)
            .OrderByDescending(x => x.SavedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SavedEvidence>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.SavedEvidence
            .AsNoTracking()
            .OrderByDescending(x => x.SavedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        SavedEvidence evidence,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default)
    {
        var tracked = dbContext.ChangeTracker
            .Entries<SavedEvidence>()
            .FirstOrDefault(e => e.Entity.Id == evidence.Id);

        if (tracked is not null)
        {
            tracked.CurrentValues.SetValues(evidence);
            if (expectedRowVersion is not null)
            {
                tracked.Property(x => x.RowVersion).OriginalValue = expectedRowVersion;
            }
        }
        else
        {
            var entry = dbContext.SavedEvidence.Update(evidence);
            if (expectedRowVersion is not null)
            {
                entry.Property(x => x.RowVersion).OriginalValue = expectedRowVersion;
            }
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "The saved evidence record was modified concurrently.",
                ex);
        }
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var evidence = await dbContext.SavedEvidence
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (evidence is null)
            return false;

        dbContext.SavedEvidence.Remove(evidence);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<int> DeleteAllByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var ownedEvidence = await dbContext.SavedEvidence
            .Where(x => x.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

        if (ownedEvidence.Count == 0)
            return 0;

        dbContext.SavedEvidence.RemoveRange(ownedEvidence);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ownedEvidence.Count;
    }
}
