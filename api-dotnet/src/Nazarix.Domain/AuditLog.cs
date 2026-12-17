namespace Nazarix.Domain;

/// <summary>
/// Immutable administrative and compliance audit trail entry.
/// </summary>
public sealed class AuditLog
{
    private AuditLog() { }

    public AuditLog(
        Guid? actorUserId,
        string? actorEmail,
        string action,
        string entityType,
        string entityId,
        string summary,
        string? metadataJson = null)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Action is required.", nameof(action));

        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required.", nameof(entityType));

        if (string.IsNullOrWhiteSpace(entityId))
            throw new ArgumentException("Entity ID is required.", nameof(entityId));

        if (string.IsNullOrWhiteSpace(summary))
            throw new ArgumentException("Summary is required.", nameof(summary));

        Id = Guid.NewGuid();
        ActorUserId = actorUserId;
        ActorEmail = string.IsNullOrWhiteSpace(actorEmail) ? null : actorEmail.Trim();
        Action = action.Trim();
        EntityType = entityType.Trim();
        EntityId = entityId.Trim();
        Summary = summary.Trim();
        MetadataJson = metadataJson;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string? ActorEmail { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
}
