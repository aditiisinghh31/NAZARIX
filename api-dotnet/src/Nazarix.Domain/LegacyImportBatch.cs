namespace Nazarix.Domain;

/// <summary>
/// Tracks an idempotent SQLite-to-SQL Server import batch without fabricating users or scans.
/// </summary>
public sealed class LegacyImportBatch
{
    private LegacyImportBatch() { }

    public LegacyImportBatch(
        string sourceDatabaseName,
        string sourceFileSha256,
        string sourceSchemaVariant,
        int recordsRead,
        int recordsImported,
        int recordsSkippedExistingId,
        int duplicateFlaggedCount,
        string status)
    {
        if (string.IsNullOrWhiteSpace(sourceDatabaseName))
            throw new ArgumentException("Source database name is required.", nameof(sourceDatabaseName));

        if (string.IsNullOrWhiteSpace(sourceFileSha256))
            throw new ArgumentException("Source file SHA-256 is required.", nameof(sourceFileSha256));

        Id = Guid.NewGuid();
        SourceDatabaseName = sourceDatabaseName.Trim();
        SourceFileSha256 = sourceFileSha256.Trim();
        SourceSchemaVariant = sourceSchemaVariant.Trim();
        RecordsRead = recordsRead;
        RecordsImported = recordsImported;
        RecordsSkippedExistingId = recordsSkippedExistingId;
        DuplicateFlaggedCount = duplicateFlaggedCount;
        Status = status.Trim();
        ExecutedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string SourceDatabaseName { get; private set; } = string.Empty;
    public string SourceFileSha256 { get; private set; } = string.Empty;
    public string SourceSchemaVariant { get; private set; } = string.Empty;
    public int RecordsRead { get; private set; }
    public int RecordsImported { get; private set; }
    public int RecordsSkippedExistingId { get; private set; }
    public int DuplicateFlaggedCount { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime ExecutedAtUtc { get; private set; }

    public ICollection<LegacyEvidenceRecord> Records { get; private set; } = new List<LegacyEvidenceRecord>();
}
