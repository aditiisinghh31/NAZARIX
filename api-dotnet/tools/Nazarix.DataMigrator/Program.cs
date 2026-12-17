using Microsoft.EntityFrameworkCore;
using Nazarix.DataMigrator;
using Nazarix.Infrastructure.Persistence;

var dryRun = args.Contains("--dry-run", StringComparer.OrdinalIgnoreCase);
var rollbackIdx = Array.FindIndex(args, a => string.Equals(a, "--rollback", StringComparison.OrdinalIgnoreCase));

if (rollbackIdx >= 0)
{
    if (rollbackIdx + 1 >= args.Length || !Guid.TryParse(args[rollbackIdx + 1], out var batchId))
    {
        Console.Error.WriteLine("Usage: --rollback <batch-guid>");
        return 1;
    }

    using var db = CreateDbContext();
    var removed = await LegacySqlServerImporter.RollbackBatchAsync(db, batchId);
    Console.WriteLine($"Rolled back batch {batchId}: removed {removed} record(s).");
    return 0;
}

var dbPaths = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToList();
if (dbPaths.Count == 0)
{
    var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
    dbPaths.Add(Path.Combine(repoRoot, "backend", "nazarix.db"));
    dbPaths.Add(Path.Combine(repoRoot, "backend", "nazarix_backup.db"));
}

NazarixDbContext? sqlContext = dryRun ? null : CreateDbContext();
try
{
    if (sqlContext is not null)
    {
        await sqlContext.Database.MigrateAsync();
    }

    var totalRead = 0;
    var totalImported = 0;
    foreach (var path in dbPaths)
    {
        var report = await LegacySqlServerImporter.ImportAsync(sqlContext, path, dryRun);
        totalRead += report.RecordsRead;
        totalImported += report.RecordsImported;
        Console.WriteLine(
            $"[{report.SourceDatabase}] Schema={report.SchemaVariant}, Read={report.RecordsRead}, Imported={report.RecordsImported}, Skipped={report.RecordsSkippedExistingId}, FlaggedDuplicates={report.DuplicateFlaggedCount}, DryRun={report.DryRun}, BatchId={report.BatchId}");
    }

    Console.WriteLine($"TOTAL: Read={totalRead}, Imported={totalImported}");
    return 0;
}
finally
{
    if (sqlContext is not null)
    {
        await sqlContext.DisposeAsync();
    }
}

static NazarixDbContext CreateDbContext()
{
    var connStr = Environment.GetEnvironmentVariable("ConnectionStrings__Nazarix")
        ?? throw new InvalidOperationException("Set ConnectionStrings__Nazarix before running live SQL Server import or rollback.");

    var options = new DbContextOptionsBuilder<NazarixDbContext>()
        .UseSqlServer(connStr)
        .Options;

    return new NazarixDbContext(options);
}
