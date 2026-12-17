using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Nazarix.Domain;
using Nazarix.Infrastructure.Persistence;

namespace Nazarix.DataMigrator;

public sealed record ExtractedLegacyRow(
    Guid Id,
    Guid? SecondaryId,
    string SourceDatabase,
    string SchemaVariant,
    string? RawPageUrl,
    string Category,
    string IndicatorsJson,
    string Explanation,
    decimal Confidence,
    string ConfidenceLabel,
    string ReviewStatus,
    DateTimeOffset OriginalCreatedAtUtc,
    string RawDetailsJson,
    string ContentFingerprintSha256);

public sealed record MigrationBatchReport(
    Guid BatchId,
    string SourceDatabase,
    string SchemaVariant,
    int RecordsRead,
    int RecordsImported,
    int RecordsSkippedExistingId,
    int DuplicateFlaggedCount,
    bool DryRun);

public static class LegacySqliteExtractor
{
    public static (string Sha256, string SchemaVariant, IReadOnlyList<ExtractedLegacyRow> Rows) ReadReadOnly(string sqliteFilePath)
    {
        if (!File.Exists(sqliteFilePath))
            throw new FileNotFoundException($"SQLite database not found: {sqliteFilePath}", sqliteFilePath);

        var fileBytes = File.ReadAllBytes(sqliteFilePath);
        var fileSha256 = Convert.ToHexStringLower(SHA256.HashData(fileBytes));
        var dbName = Path.GetFileName(sqliteFilePath);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = sqliteFilePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        using var conn = new SqliteConnection(connectionString);
        conn.Open();

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var pragmaCmd = conn.CreateCommand())
        {
            pragmaCmd.CommandText = "PRAGMA table_info(evidence_records);";
            using var reader = pragmaCmd.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }

        var isV2Schema = columns.Contains("page_url") && columns.Contains("indicators");
        var schemaVariant = isV2Schema ? "evidence_records_v2" : "evidence_records_v1_backup";

        var rows = new List<ExtractedLegacyRow>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM evidence_records ORDER BY created_at ASC;";
        using var r = cmd.ExecuteReader();

        while (r.Read())
        {
            var id = Guid.Parse(r["id"].ToString()!);
            var category = r["category"].ToString() ?? throw new InvalidDataException($"Missing category on {id}");
            var reviewStatus = ReviewStatuses.NormalizeOrDefault(r["review_status"].ToString());
            var createdAt = DateTimeOffset.Parse(r["created_at"].ToString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            var rawDetails = r["details"]?.ToString() ?? "{}";

            Guid? secondaryId = null;
            string? pageUrl = null;
            string indicatorsJson = "[]";
            string explanation = string.Empty;
            decimal confidence = 0.75m;
            string confidenceLabel = "Rule-based match";

            using var detailsDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(rawDetails) ? "{}" : rawDetails);
            var root = detailsDoc.RootElement;

            if (isV2Schema)
            {
                pageUrl = r["page_url"] == DBNull.Value ? null : r["page_url"]?.ToString();
                indicatorsJson = r["indicators"] == DBNull.Value || string.IsNullOrWhiteSpace(r["indicators"]?.ToString())
                    ? "[]"
                    : r["indicators"].ToString()!;
                explanation = r["explanation"] == DBNull.Value ? string.Empty : r["explanation"]?.ToString() ?? string.Empty;
                confidence = Convert.ToDecimal(r["confidence"], CultureInfo.InvariantCulture);
                confidenceLabel = r["confidence_label"] == DBNull.Value ? "Rule-based match" : r["confidence_label"]?.ToString() ?? "Rule-based match";
            }
            else
            {
                if (root.TryGetProperty("id", out var innerIdEl) && Guid.TryParse(innerIdEl.GetString(), out var parsedInner))
                    secondaryId = parsedInner;
                if (root.TryGetProperty("page_url", out var urlEl))
                    pageUrl = urlEl.GetString();
                if (root.TryGetProperty("indicators", out var indEl))
                    indicatorsJson = indEl.GetRawText();
                if (root.TryGetProperty("explanation", out var expEl))
                    explanation = expEl.GetString() ?? string.Empty;
                if (root.TryGetProperty("confidence_label", out var labelEl))
                    confidenceLabel = labelEl.GetString() ?? "Rule-based match";

                var rawConf = r["confidence"]?.ToString();
                if (!decimal.TryParse(rawConf, NumberStyles.Number, CultureInfo.InvariantCulture, out confidence))
                    confidence = 0.75m;
            }

            var fingerprint = ComputeFingerprint(pageUrl, category, indicatorsJson, createdAt);
            rows.Add(new ExtractedLegacyRow(
                id,
                secondaryId,
                dbName,
                schemaVariant,
                pageUrl,
                category,
                indicatorsJson,
                explanation,
                Math.Round(confidence, 3, MidpointRounding.AwayFromZero),
                confidenceLabel,
                reviewStatus,
                createdAt,
                rawDetails,
                fingerprint));
        }

        return (fileSha256, schemaVariant, rows);
    }

    private static string ComputeFingerprint(
        string? pageUrl,
        string category,
        string indicatorsJson,
        DateTimeOffset createdAt)
    {
        var normalizedUrl = (pageUrl ?? string.Empty).Trim().ToLowerInvariant();
        var normalizedCat = category.Trim().ToLowerInvariant();
        var payload = $"{normalizedUrl}|{normalizedCat}|{indicatorsJson}|{createdAt.UtcDateTime:yyyy-MM-ddTHH:mm:ss}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}

public static class LegacySqlServerImporter
{
    public static async Task<MigrationBatchReport> ImportAsync(
        NazarixDbContext? dbContext,
        string sqliteFilePath,
        bool dryRun,
        CancellationToken cancellationToken = default)
    {
        var (sha256, schemaVariant, extracted) = LegacySqliteExtractor.ReadReadOnly(sqliteFilePath);
        var dbName = Path.GetFileName(sqliteFilePath);

        if (dryRun || dbContext is null)
        {
            var seenFingerprints = new HashSet<string>(StringComparer.Ordinal);
            var dupCount = 0;
            foreach (var row in extracted)
            {
                if (!seenFingerprints.Add(row.ContentFingerprintSha256))
                    dupCount++;
            }

            return new MigrationBatchReport(
                Guid.Empty,
                dbName,
                schemaVariant,
                extracted.Count,
                0,
                0,
                dupCount,
                DryRun: true);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existingIds = await dbContext.LegacyEvidenceRecords
            .AsNoTracking()
            .Select(x => x.Id)
            .ToHashSetAsync(cancellationToken);

        var existingByFingerprint = await dbContext.LegacyEvidenceRecords
            .AsNoTracking()
            .GroupBy(x => x.ContentFingerprintSha256)
            .Select(g => new { Fingerprint = g.Key, FirstId = g.OrderBy(x => x.OriginalCreatedAtUtc).First().Id })
            .ToDictionaryAsync(x => x.Fingerprint, x => x.FirstId, cancellationToken);

        var batchId = Guid.NewGuid();
        var toInsert = new List<LegacyEvidenceRecord>();
        var skipped = 0;
        var flaggedDuplicates = 0;

        foreach (var row in extracted)
        {
            if (existingIds.Contains(row.Id))
            {
                skipped++;
                continue;
            }

            Guid? possibleDuplicateOf = null;
            var dupStatus = DuplicateReviewStatuses.None;
            if (existingByFingerprint.TryGetValue(row.ContentFingerprintSha256, out var firstId))
            {
                possibleDuplicateOf = firstId;
                dupStatus = DuplicateReviewStatuses.FlaggedForReview;
                flaggedDuplicates++;
            }
            else
            {
                existingByFingerprint[row.ContentFingerprintSha256] = row.Id;
            }

            toInsert.Add(new LegacyEvidenceRecord(
                id: row.Id,
                legacyImportBatchId: batchId,
                legacySecondaryId: row.SecondaryId,
                sourceDatabase: row.SourceDatabase,
                rawPageUrl: row.RawPageUrl,
                category: row.Category,
                indicatorsJson: row.IndicatorsJson,
                explanation: row.Explanation,
                confidence: row.Confidence,
                confidenceLabel: row.ConfidenceLabel,
                reviewStatus: row.ReviewStatus,
                originalCreatedAtUtc: row.OriginalCreatedAtUtc,
                rawDetailsJson: row.RawDetailsJson,
                contentFingerprintSha256: row.ContentFingerprintSha256,
                possibleDuplicateOfId: possibleDuplicateOf,
                duplicateReviewStatus: dupStatus));
        }

        // Create batch header with final accurate counts
        var batch = new LegacyImportBatch(
            sourceDatabaseName: dbName,
            sourceFileSha256: sha256,
            sourceSchemaVariant: schemaVariant,
            recordsRead: extracted.Count,
            recordsImported: toInsert.Count,
            recordsSkippedExistingId: skipped,
            duplicateFlaggedCount: flaggedDuplicates,
            status: "Completed");

        // Align batch FK by overwriting with batch.Id
        var finalRecords = toInsert.Select(r => new LegacyEvidenceRecord(
            r.Id,
            batch.Id,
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
            r.RawDetailsJson,
            r.ContentFingerprintSha256,
            r.PossibleDuplicateOfId,
            r.DuplicateReviewStatus)).ToList();

        await dbContext.LegacyImportBatches.AddAsync(batch, cancellationToken);
        await dbContext.LegacyEvidenceRecords.AddRangeAsync(finalRecords, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MigrationBatchReport(
            batch.Id,
            dbName,
            schemaVariant,
            extracted.Count,
            finalRecords.Count,
            skipped,
            flaggedDuplicates,
            DryRun: false);
    }

    public static async Task<int> RollbackBatchAsync(
        NazarixDbContext dbContext,
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        var batch = await dbContext.LegacyImportBatches
            .Include(b => b.Records)
            .FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);

        if (batch is null)
            return 0;

        var count = batch.Records.Count;
        dbContext.LegacyImportBatches.Remove(batch);
        await dbContext.SaveChangesAsync(cancellationToken);
        return count;
    }
}
