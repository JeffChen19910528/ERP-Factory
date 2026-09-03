using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClosingConcurrencyUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YearEndClosing_FiscalYearId",
                schema: "finance",
                table: "YearEndClosing");

            migrationBuilder.DropIndex(
                name: "IX_PeriodClosing_FiscalPeriodId",
                schema: "finance",
                table: "PeriodClosing");

            migrationBuilder.CreateIndex(
                name: "UX_YearEndClosing_FiscalYear_PendingApproval",
                schema: "finance",
                table: "YearEndClosing",
                column: "FiscalYearId",
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_PeriodClosing_FiscalPeriod_PendingApproval",
                schema: "finance",
                table: "PeriodClosing",
                column: "FiscalPeriodId",
                unique: true,
                filter: "[Status] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_YearEndClosing_FiscalYear_PendingApproval",
                schema: "finance",
                table: "YearEndClosing");

            migrationBuilder.DropIndex(
                name: "UX_PeriodClosing_FiscalPeriod_PendingApproval",
                schema: "finance",
                table: "PeriodClosing");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_FiscalYearId",
                schema: "finance",
                table: "YearEndClosing",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_FiscalPeriodId",
                schema: "finance",
                table: "PeriodClosing",
                column: "FiscalPeriodId");
        }
    }
}
