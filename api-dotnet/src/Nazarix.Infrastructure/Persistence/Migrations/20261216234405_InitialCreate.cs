using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nazarix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SavedEvidence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvidenceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RuleId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Evidence = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Context = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    SourceStart = table.Column<int>(type: "int", nullable: false),
                    SourceEnd = table.Column<int>(type: "int", nullable: false),
                    Explanation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Recommendation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PageUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ReviewStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Needs Review"),
                    SavedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedEvidence", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SavedEvidence_ReviewStatus",
                table: "SavedEvidence",
                column: "ReviewStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SavedEvidence_SavedAtUtc",
                table: "SavedEvidence",
                column: "SavedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SavedEvidence");
        }
    }
}
