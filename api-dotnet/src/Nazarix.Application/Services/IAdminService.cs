using Nazarix.Application.DTOs;

namespace Nazarix.Application.Services;

public sealed record AdminActionResult<T>(
    bool Succeeded,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    T? Value = default);

public interface IAdminService
{
    Task<AdminOverviewResponse> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<AdminActionResult<AdminUserSummaryDto>> UpdateUserRolesAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default);
    Task<AdminActionResult<AdminUserSummaryDto>> SetUserLockoutAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid targetUserId,
        UpdateUserLockoutRequest request,
        CancellationToken cancellationToken = default);
    Task<AdminActionResult<SavedEvidenceDto>> ModerateEvidenceAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid evidenceId,
        AdminModerateEvidenceRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<LegacyEvidenceOverviewResponse> GetLegacyEvidenceAsync(int limit = 100, CancellationToken cancellationToken = default);
}
