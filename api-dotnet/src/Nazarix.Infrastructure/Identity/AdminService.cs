using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;
using Nazarix.Domain;
using Nazarix.Infrastructure.Persistence;

namespace Nazarix.Infrastructure.Identity;

public sealed class AdminService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    NazarixDbContext dbContext,
    ISavedEvidenceRepository evidenceRepository,
    IAuditLogRepository auditLogRepository,
    ILegacyEvidenceRepository legacyEvidenceRepository) : IAdminService
{
    public async Task<AdminOverviewResponse> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var users = await dbContext.Users.AsNoTracking().ToListAsync(cancellationToken);
        var evidence = await dbContext.SavedEvidence.AsNoTracking().ToListAsync(cancellationToken);
        var batches = await legacyEvidenceRepository.GetBatchesAsync(cancellationToken);
        var legacyCount = await legacyEvidenceRepository.CountRecordsAsync(cancellationToken);
        var auditCount = await auditLogRepository.CountAsync(cancellationToken);

        return new AdminOverviewResponse(
            TotalUsers: users.Count,
            LockedUsers: users.Count(u => u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd > now),
            TotalSavedEvidence: evidence.Count,
            NeedsReviewCount: evidence.Count(e => e.ReviewStatus == ReviewStatuses.NeedsReview),
            ReviewedCount: evidence.Count(e => e.ReviewStatus == ReviewStatuses.Reviewed),
            DismissedCount: evidence.Count(e => e.ReviewStatus == ReviewStatuses.Dismissed),
            HighSeverityCount: evidence.Count(e => string.Equals(e.Severity, "High", StringComparison.OrdinalIgnoreCase)),
            LegacyImportBatchesCount: batches.Count,
            LegacyEvidenceRecordsCount: legacyCount,
            AuditLogsCount: auditCount);
    }

    public async Task<IReadOnlyList<AdminUserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync(cancellationToken);

        var evidenceCounts = await dbContext.SavedEvidence
            .AsNoTracking()
            .GroupBy(e => e.OwnerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OwnerId, x => x.Count, cancellationToken);

        var result = new List<AdminUserSummaryDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var isLocked = user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd > now;
            result.Add(new AdminUserSummaryDto(
                Id: user.Id,
                Email: user.Email ?? string.Empty,
                DisplayName: user.DisplayName,
                Roles: roles.ToList(),
                IsLockedOut: isLocked,
                LockoutEndUtc: isLocked ? user.LockoutEnd : null,
                SavedEvidenceCount: evidenceCounts.GetValueOrDefault(user.Id, 0)));
        }

        return result;
    }

    public async Task<AdminActionResult<AdminUserSummaryDto>> UpdateUserRolesAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid targetUserId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var targetUser = await userManager.FindByIdAsync(targetUserId.ToString());
        if (targetUser is null)
        {
            return new AdminActionResult<AdminUserSummaryDto>(false, "not_found", "User account was not found.");
        }

        var normalizedRoles = new List<string>();
        foreach (var raw in request.Roles)
        {
            var match = Roles.All.FirstOrDefault(r => string.Equals(r, raw?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return new AdminActionResult<AdminUserSummaryDto>(
                    false,
                    "invalid_role",
                    $"Role '{raw}' is invalid. Allowed roles: {string.Join(", ", Roles.All)}.");
            }

            if (!normalizedRoles.Contains(match, StringComparer.Ordinal))
            {
                normalizedRoles.Add(match);
            }
        }

        if (normalizedRoles.Count == 0)
        {
            return new AdminActionResult<AdminUserSummaryDto>(false, "invalid_role", "At least one role is required.");
        }

        var currentRoles = (await userManager.GetRolesAsync(targetUser)).ToList();
        if (targetUser.Id == actorUserId && !normalizedRoles.Contains(Roles.Admin, StringComparer.Ordinal))
        {
            return new AdminActionResult<AdminUserSummaryDto>(
                false,
                "self_demotion_blocked",
                "Administrators cannot remove their own Admin role.");
        }

        foreach (var role in normalizedRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        var toRemove = currentRoles.Except(normalizedRoles, StringComparer.Ordinal).ToArray();
        var toAdd = normalizedRoles.Except(currentRoles, StringComparer.Ordinal).ToArray();

        if (toRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(targetUser, toRemove);
            if (!removeResult.Succeeded)
            {
                return new AdminActionResult<AdminUserSummaryDto>(
                    false,
                    "role_update_failed",
                    string.Join(" ", removeResult.Errors.Select(e => e.Description)));
            }
        }

        if (toAdd.Length > 0)
        {
            var addResult = await userManager.AddToRolesAsync(targetUser, toAdd);
            if (!addResult.Succeeded)
            {
                return new AdminActionResult<AdminUserSummaryDto>(
                    false,
                    "role_update_failed",
                    string.Join(" ", addResult.Errors.Select(e => e.Description)));
            }
        }

        await auditLogRepository.AddAsync(
            new AuditLog(
                actorUserId,
                actorEmail,
                "UserRolesUpdated",
                "ApplicationUser",
                targetUser.Id.ToString(),
                $"Updated roles for {targetUser.Email} from [{string.Join(", ", currentRoles)}] to [{string.Join(", ", normalizedRoles)}].",
                JsonSerializer.Serialize(new { before = currentRoles, after = normalizedRoles })),
            cancellationToken);

        var count = await dbContext.SavedEvidence.CountAsync(e => e.OwnerId == targetUser.Id, cancellationToken);
        var isLocked = targetUser.LockoutEnabled && targetUser.LockoutEnd.HasValue && targetUser.LockoutEnd > DateTimeOffset.UtcNow;

        return new AdminActionResult<AdminUserSummaryDto>(
            true,
            Value: new AdminUserSummaryDto(
                targetUser.Id,
                targetUser.Email ?? string.Empty,
                targetUser.DisplayName,
                normalizedRoles,
                isLocked,
                isLocked ? targetUser.LockoutEnd : null,
                count));
    }

    public async Task<AdminActionResult<AdminUserSummaryDto>> SetUserLockoutAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid targetUserId,
        UpdateUserLockoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == actorUserId && request.Locked)
        {
            return new AdminActionResult<AdminUserSummaryDto>(
                false,
                "self_lockout_blocked",
                "Administrators cannot lock their own active account.");
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId.ToString());
        if (targetUser is null)
        {
            return new AdminActionResult<AdminUserSummaryDto>(false, "not_found", "User account was not found.");
        }

        if (request.Locked)
        {
            await userManager.SetLockoutEnabledAsync(targetUser, true);
            await userManager.SetLockoutEndDateAsync(targetUser, DateTimeOffset.UtcNow.AddYears(10));
        }
        else
        {
            await userManager.SetLockoutEndDateAsync(targetUser, null);
            await userManager.ResetAccessFailedCountAsync(targetUser);
        }

        await auditLogRepository.AddAsync(
            new AuditLog(
                actorUserId,
                actorEmail,
                request.Locked ? "UserLocked" : "UserUnlocked",
                "ApplicationUser",
                targetUser.Id.ToString(),
                $"{(request.Locked ? "Locked" : "Unlocked")} account {targetUser.Email}.",
                JsonSerializer.Serialize(new { request.Locked, request.Reason })),
            cancellationToken);

        var roles = (await userManager.GetRolesAsync(targetUser)).ToList();
        var count = await dbContext.SavedEvidence.CountAsync(e => e.OwnerId == targetUser.Id, cancellationToken);
        var isLocked = targetUser.LockoutEnabled && targetUser.LockoutEnd.HasValue && targetUser.LockoutEnd > DateTimeOffset.UtcNow;

        return new AdminActionResult<AdminUserSummaryDto>(
            true,
            Value: new AdminUserSummaryDto(
                targetUser.Id,
                targetUser.Email ?? string.Empty,
                targetUser.DisplayName,
                roles,
                isLocked,
                isLocked ? targetUser.LockoutEnd : null,
                count));
    }

    public async Task<AdminActionResult<SavedEvidenceDto>> ModerateEvidenceAsync(
        Guid actorUserId,
        string? actorEmail,
        Guid evidenceId,
        AdminModerateEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ReviewStatuses.IsValid(request.ReviewStatus?.Trim()))
        {
            return new AdminActionResult<SavedEvidenceDto>(
                false,
                "invalid_status",
                $"ReviewStatus must be one of: {string.Join(", ", ReviewStatuses.Allowed)}.");
        }

        var entity = await evidenceRepository.GetByIdAsync(evidenceId, cancellationToken);
        if (entity is null)
        {
            return new AdminActionResult<SavedEvidenceDto>(false, "not_found", "Evidence record was not found.");
        }

        var previous = entity.ReviewStatus;
        var nextStatus = ReviewStatuses.NormalizeOrDefault(request.ReviewStatus);
        entity.UpdateReviewStatus(nextStatus);
        await evidenceRepository.UpdateAsync(entity, expectedRowVersion: null, cancellationToken);

        await auditLogRepository.AddAsync(
            new AuditLog(
                actorUserId,
                actorEmail,
                "EvidenceModerated",
                "SavedEvidence",
                entity.Id.ToString(),
                $"Moderated evidence {entity.EvidenceId} ({entity.Category}) from '{previous}' to '{nextStatus}'.",
                JsonSerializer.Serialize(new { before = previous, after = nextStatus, request.Reason })),
            cancellationToken);

        return new AdminActionResult<SavedEvidenceDto>(true, Value: SavedEvidenceDto.FromEntity(entity));
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var logs = await auditLogRepository.GetLatestAsync(limit, cancellationToken);
        return logs
            .Select(x => new AuditLogDto(
                x.Id,
                x.ActorUserId,
                x.ActorEmail,
                x.Action,
                x.EntityType,
                x.EntityId,
                x.Summary,
                x.MetadataJson,
                x.CreatedAtUtc))
            .ToList();
    }

    public async Task<LegacyEvidenceOverviewResponse> GetLegacyEvidenceAsync(
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var batches = await legacyEvidenceRepository.GetBatchesAsync(cancellationToken);
        var records = await legacyEvidenceRepository.GetRecordsAsync(limit, cancellationToken);
        var totalRecords = await legacyEvidenceRepository.CountRecordsAsync(cancellationToken);
        var flaggedCount = await legacyEvidenceRepository.CountFlaggedDuplicatesAsync(cancellationToken);

        return new LegacyEvidenceOverviewResponse(
            TotalBatches: batches.Count,
            TotalRecords: totalRecords,
            FlaggedDuplicatesCount: flaggedCount,
            Batches: batches.Select(b => new LegacyImportBatchDto(
                b.Id,
                b.SourceDatabaseName,
                b.SourceFileSha256,
                b.SourceSchemaVariant,
                b.RecordsRead,
                b.RecordsImported,
                b.RecordsSkippedExistingId,
                b.DuplicateFlaggedCount,
                b.Status,
                b.ExecutedAtUtc)).ToList(),
            Records: records.Select(r => new LegacyEvidenceRecordDto(
                r.Id,
                r.LegacyImportBatchId,
                r.LegacySecondaryId,
                r.SourceDatabase,
                r.RawPageUrl,
                r.Category,
                r.IndicatorsJson,
                r.Explanation,
                r.Confidence,
                r.ConfidenceLabel,
                r.ReviewStatus,
                r.OriginalCreatedAtUtc,
                r.ContentFingerprintSha256,
                r.PossibleDuplicateOfId,
                r.DuplicateReviewStatus)).ToList());
    }
}
