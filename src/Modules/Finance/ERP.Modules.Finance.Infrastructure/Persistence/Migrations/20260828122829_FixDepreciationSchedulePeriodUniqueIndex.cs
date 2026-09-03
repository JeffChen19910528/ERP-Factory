using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Corrective migration (Financial Closing sprint, 2026-08-28): the Depreciation sprint's own security
    /// review found that AddDepreciation's original "IX_DepreciationSchedulePeriod_DepreciationRunId_Status"
    /// index was non-unique/unfiltered and enforced no actual database-level "no double depreciation"
    /// guarantee. The EF configuration was fixed in code at that time (a real filtered unique index on
    /// (DepreciationScheduleId, FiscalPeriodId), scoped to Posted/Adjusted rows), but no migration was ever
    /// generated to apply that fix to the database itself - the model snapshot silently drifted ahead of the
    /// migration history. This migration closes that gap: drops the old, non-functional index and creates the
    /// real one, so a fresh `dotnet ef database update` run against any environment (including one that never
    /// saw this drift) ends up with the correct constraint either way.
    /// </summary>
    public partial class FixDepreciationSchedulePeriodUniqueIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DepreciationSchedulePeriod_DepreciationRunId_Status",
                schema: "finance",
                table: "DepreciationSchedulePeriod");

            migrationBuilder.CreateIndex(
                name: "UX_DepreciationSchedulePeriod_Schedule_FiscalPeriod_Posted",
                schema: "finance",
                table: "DepreciationSchedulePeriod",
                columns: new[] { "DepreciationScheduleId", "FiscalPeriodId" },
                unique: true,
                filter: "[Status] IN (1, 3)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_DepreciationSchedulePeriod_Schedule_FiscalPeriod_Posted",
                schema: "finance",
                table: "DepreciationSchedulePeriod");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedulePeriod_DepreciationRunId_Status",
                schema: "finance",
                table: "DepreciationSchedulePeriod",
                columns: new[] { "DepreciationRunId", "Status" });
        }
    }
}
