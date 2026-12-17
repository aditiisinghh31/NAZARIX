using Microsoft.EntityFrameworkCore;
using Nazarix.Application.Abstractions;
using Nazarix.Domain;

namespace Nazarix.Infrastructure.Persistence.Repositories;

public sealed class AuditLogRepository(NazarixDbContext dbContext) : IAuditLogRepository
{
    public async Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default)
    {
        await dbContext.AuditLogs.AddAsync(entry, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetLatestAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        var bounded = Math.Clamp(limit, 1, 500);
        return await dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(bounded)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
        => await dbContext.AuditLogs.CountAsync(cancellationToken);
}
