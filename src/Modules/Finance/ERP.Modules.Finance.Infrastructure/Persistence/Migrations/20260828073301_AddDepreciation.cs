using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDepreciation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DepreciationRun",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ScopeType = table.Column<int>(type: "int", nullable: false),
                    ScopeAssetCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ScopeAssetIdsCsv = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_DepreciationRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DepreciationRunNumberSequence",
                schema: "finance",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciationRunNumberSequence", x => new { x.CompanyId, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "DepreciationSchedule",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    DepreciableBase = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ResidualValue = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    UsefulLifeMonths = table.Column<int>(type: "int", nullable: true),
                    DepreciationRate = table.Column<decimal>(type: "decimal(9,6)", nullable: true),
                    TotalProductionUnits = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    DepreciationStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DepreciationEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_DepreciationSchedule", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DepreciationRunLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepreciationRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepreciationScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepreciationSchedulePeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DepreciationAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    SkipReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciationRunLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepreciationRunLine_DepreciationRun_DepreciationRunId",
                        column: x => x.DepreciationRunId,
                        principalSchema: "finance",
                        principalTable: "DepreciationRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DepreciationSchedulePeriod",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepreciationScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DepreciationAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    AccumulatedDepreciationAsOf = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    NetBookValueAsOf = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ActualUnitsProduced = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DepreciationRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsAdjustment = table.Column<bool>(type: "bit", nullable: false),
                    AdjustmentReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciationSchedulePeriod", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepreciationSchedulePeriod_DepreciationSchedule_DepreciationScheduleId",
                        column: x => x.DepreciationScheduleId,
                        principalSchema: "finance",
                        principalTable: "DepreciationSchedule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_CompanyId",
                schema: "finance",
                table: "DepreciationRun",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_CompanyId_RunNumber",
                schema: "finance",
                table: "DepreciationRun",
                columns: new[] { "CompanyId", "RunNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_Status",
                schema: "finance",
                table: "DepreciationRun",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_TenantId",
                schema: "finance",
                table: "DepreciationRun",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRun_WorkflowInstanceId",
                schema: "finance",
                table: "DepreciationRun",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRunLine_DepreciationRunId",
                schema: "finance",
                table: "DepreciationRunLine",
                column: "DepreciationRunId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationRunLine_FixedAssetId",
                schema: "finance",
                table: "DepreciationRunLine",
                column: "FixedAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedule_AssetCategoryId",
                schema: "finance",
                table: "DepreciationSchedule",
                column: "AssetCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedule_CompanyId",
                schema: "finance",
                table: "DepreciationSchedule",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedule_FixedAssetId",
                schema: "finance",
                table: "DepreciationSchedule",
                column: "FixedAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedule_Status",
                schema: "finance",
                table: "DepreciationSchedule",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedule_TenantId",
                schema: "finance",
                table: "DepreciationSchedule",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedulePeriod_DepreciationRunId_Status",
                schema: "finance",
                table: "DepreciationSchedulePeriod",
                columns: new[] { "DepreciationRunId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedulePeriod_DepreciationScheduleId",
                schema: "finance",
                table: "DepreciationSchedulePeriod",
                column: "DepreciationScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciationSchedulePeriod_FiscalPeriodId",
                schema: "finance",
                table: "DepreciationSchedulePeriod",
                column: "FiscalPeriodId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DepreciationRunLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "DepreciationRunNumberSequence",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "DepreciationSchedulePeriod",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "DepreciationRun",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "DepreciationSchedule",
                schema: "finance");
        }
    }
}
