using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialClosing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NOTE: pre-existing model/migration drift on DepreciationSchedulePeriod's own index (unrelated to
            // Financial Closing, predates this sprint) was deliberately excluded here - this migration is kept
            // purely additive (new tables only), per this sprint's own constraint. See the Financial Closing
            // implementation report for details; a separate, dedicated migration should reconcile that drift.
            migrationBuilder.CreateTable(
                name: "PeriodClosing",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClosingType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodClosing", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "YearEndClosing",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClosingType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YearEndClosing", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClosingChecklistItem",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodClosingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemType = table.Column<int>(type: "int", nullable: false),
                    Result = table.Column<int>(type: "int", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OverrideJustification = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClosingChecklistItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClosingChecklistItem_PeriodClosing_PeriodClosingId",
                        column: x => x.PeriodClosingId,
                        principalSchema: "finance",
                        principalTable: "PeriodClosing",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClosingChecklistItem_PeriodClosingId",
                schema: "finance",
                table: "ClosingChecklistItem",
                column: "PeriodClosingId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_CompanyId",
                schema: "finance",
                table: "PeriodClosing",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_FiscalPeriodId",
                schema: "finance",
                table: "PeriodClosing",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_FiscalYearId",
                schema: "finance",
                table: "PeriodClosing",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_Status",
                schema: "finance",
                table: "PeriodClosing",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_TenantId",
                schema: "finance",
                table: "PeriodClosing",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodClosing_WorkflowInstanceId",
                schema: "finance",
                table: "PeriodClosing",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_CompanyId",
                schema: "finance",
                table: "YearEndClosing",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_FiscalYearId",
                schema: "finance",
                table: "YearEndClosing",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_Status",
                schema: "finance",
                table: "YearEndClosing",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_TenantId",
                schema: "finance",
                table: "YearEndClosing",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_YearEndClosing_WorkflowInstanceId",
                schema: "finance",
                table: "YearEndClosing",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClosingChecklistItem",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "YearEndClosing",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "PeriodClosing",
                schema: "finance");
        }
    }
}
