using Nazarix.Domain;

namespace Nazarix.Application.Abstractions;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLog>> GetLatestAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
