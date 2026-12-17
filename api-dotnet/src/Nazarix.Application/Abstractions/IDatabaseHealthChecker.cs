namespace Nazarix.Application.Abstractions;

/// <summary>
/// Checks whether the backing database is reachable.
/// </summary>
public interface IDatabaseHealthChecker
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}
