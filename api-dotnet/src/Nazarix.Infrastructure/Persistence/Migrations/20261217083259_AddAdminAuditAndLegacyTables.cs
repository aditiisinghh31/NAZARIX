using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nazarix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminAuditAndLegacyTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActorEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LegacyImportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceDatabaseName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceFileSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SourceSchemaVariant = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RecordsRead = table.Column<int>(type: "int", nullable: false),
                    RecordsImported = table.Column<int>(type: "int", nullable: false),
                    RecordsSkippedExistingId = table.Column<int>(type: "int", nullable: false),
                    DuplicateFlaggedCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ExecutedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyImportBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LegacyEvidenceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegacyImportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegacySecondaryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceDatabase = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RawPageUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IndicatorsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Explanation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Confidence = table.Column<decimal>(type: "decimal(4,3)", precision: 4, scale: 3, nullable: false),
                    ConfidenceLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReviewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OriginalCreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RawDetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContentFingerprintSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PossibleDuplicateOfId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DuplicateReviewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyEvidenceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyEvidenceRecords_LegacyImportBatches_LegacyImportBatchId",
                        column: x => x.LegacyImportBatchId,
                        principalTable: "LegacyImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorUserId",
                table: "AuditLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CreatedAtUtc",
                table: "AuditLogs",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyEvidenceRecords_ContentFingerprintSha256",
                table: "LegacyEvidenceRecords",
                column: "ContentFingerprintSha256");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyEvidenceRecords_LegacyImportBatchId",
                table: "LegacyEvidenceRecords",
                column: "LegacyImportBatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "LegacyEvidenceRecords");

            migrationBuilder.DropTable(
                name: "LegacyImportBatches");
        }
    }
}
