using Microsoft.Data.Sqlite;
using Nazarix.DataMigrator;

namespace Nazarix.UnitTests;

public sealed class LegacyDataMigratorTests
{
    [Fact]
    public void ReadReadOnly_SupportsBothV2AndV1BackupSchemasAndPreservesIds()
    {
        var tempDir = Directory.CreateTempSubdirectory("nazarix-legacy-test-");
        try
        {
            var v2Path = Path.Combine(tempDir.FullName, "nazarix.db");
            var v1Path = Path.Combine(tempDir.FullName, "nazarix_backup.db");
            var v2Id = Guid.Parse("35075bc6-e2ec-4a6e-aedd-199d904d8088");
            var v1Id = Guid.Parse("5ec1f3eb-27c3-4c76-8231-281cc5ac0482");
            var v1InnerId = Guid.Parse("2792abe3-3667-4b24-856d-90eea42c7289");

            CreateV2Sqlite(v2Path, v2Id);
            CreateV1BackupSqlite(v1Path, v1Id, v1InnerId);

            var (_, schemaV2, rowsV2) = LegacySqliteExtractor.ReadReadOnly(v2Path);
            Assert.Equal("evidence_records_v2", schemaV2);
            var r2 = Assert.Single(rowsV2);
            Assert.Equal(v2Id, r2.Id);
            Assert.Null(r2.SecondaryId);
            Assert.Equal("https://example.com/product", r2.RawPageUrl);
            Assert.Equal(0.75m, r2.Confidence);

            var (_, schemaV1, rowsV1) = LegacySqliteExtractor.ReadReadOnly(v1Path);
            Assert.Equal("evidence_records_v1_backup", schemaV1);
            var r1 = Assert.Single(rowsV1);
            Assert.Equal(v1Id, r1.Id);
            Assert.Equal(v1InnerId, r1.SecondaryId);
            Assert.Equal("https://example.com/product", r1.RawPageUrl);
            Assert.Equal(0.75m, r1.Confidence);
            Assert.Equal("Needs Review", r1.ReviewStatus);
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    private static void CreateV2Sqlite(string path, Guid id)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE evidence_records (
                id TEXT PRIMARY KEY,
                page_url TEXT,
                category TEXT NOT NULL,
                indicators TEXT,
                explanation TEXT,
                confidence REAL,
                confidence_label TEXT,
                review_status TEXT NOT NULL,
                created_at TEXT NOT NULL,
                details TEXT
            );
            INSERT INTO evidence_records VALUES (
                $id, 'https://example.com/product', 'False Urgency',
                '["only 2 minutes left"]', 'Urgency text', 0.75, 'Rule-based match',
                'Needs Review', '2026-12-14T18:34:11.337870+00:00', '{"page_url":"https://example.com/product"}'
            );
            """;
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.ExecuteNonQuery();
    }

    private static void CreateV1BackupSqlite(string path, Guid id, Guid innerId)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE evidence_records (
                id TEXT PRIMARY KEY,
                category TEXT NOT NULL,
                evidence TEXT,
                confidence TEXT,
                review_status TEXT NOT NULL,
                created_at TEXT NOT NULL,
                details TEXT
            );
            INSERT INTO evidence_records VALUES (
                $id, 'False Urgency', '', '0.75', 'Needs Review',
                '2026-12-14T17:34:14.361174+00:00',
                $details
            );
            """;
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.Parameters.AddWithValue(
            "$details",
            $$$"""{"id":"{{{innerId}}}","page_url":"https://example.com/product","indicators":["hurry up"],"explanation":"Urgency wording","confidence":0.75,"confidence_label":"Rule-based match"}""");
        cmd.ExecuteNonQuery();
    }
}
