using Nazarix.Application.Abstractions;

namespace Nazarix.Infrastructure.Persistence;

public sealed class DatabaseHealthChecker(NazarixDbContext dbContext)
    : IDatabaseHealthChecker
{
    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            return false;
        }
    }
}
