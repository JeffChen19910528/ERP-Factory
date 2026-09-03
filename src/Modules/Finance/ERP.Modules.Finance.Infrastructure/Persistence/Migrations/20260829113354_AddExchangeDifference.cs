using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExchangeDifference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RevaluationRun",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DifferenceType = table.Column<int>(type: "int", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevaluationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ScopeType = table.Column<int>(type: "int", nullable: false),
                    ScopeCurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ScopeAccountIdsCsv = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ExchangeGainAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExchangeLossAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalVoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_RevaluationRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RevaluationRunNumberSequence",
                schema: "finance",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevaluationRunNumberSequence", x => new { x.CompanyId, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "RevaluationResult",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevaluationRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountGroup = table.Column<int>(type: "int", nullable: false),
                    ForeignCurrencyAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    PreviousRate = table.Column<decimal>(type: "decimal(18,8)", nullable: false),
                    RevaluationRate = table.Column<decimal>(type: "decimal(18,8)", nullable: false),
                    CarryingFunctionalAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    RevaluedFunctionalAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ExchangeDifferenceAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    DifferenceOutcome = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    SkipReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SettlementSourceType = table.Column<int>(type: "int", nullable: true),
                    SettlementReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PostedIdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevaluationResult", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RevaluationResult_RevaluationRun_RevaluationRunId",
                        column: x => x.RevaluationRunId,
                        principalSchema: "finance",
                        principalTable: "RevaluationRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationResult_AccountId",
                schema: "finance",
                table: "RevaluationResult",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationResult_FiscalPeriodId",
                schema: "finance",
                table: "RevaluationResult",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationResult_RevaluationRunId",
                schema: "finance",
                table: "RevaluationResult",
                column: "RevaluationRunId");

            migrationBuilder.CreateIndex(
                name: "UX_RevaluationResult_Company_PostedIdempotencyKey",
                schema: "finance",
                table: "RevaluationResult",
                columns: new[] { "CompanyId", "PostedIdempotencyKey" },
                unique: true,
                filter: "[PostedIdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_CompanyId",
                schema: "finance",
                table: "RevaluationRun",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_CompanyId_RunNumber",
                schema: "finance",
                table: "RevaluationRun",
                columns: new[] { "CompanyId", "RunNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_FiscalPeriodId",
                schema: "finance",
                table: "RevaluationRun",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_Status",
                schema: "finance",
                table: "RevaluationRun",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_TenantId",
                schema: "finance",
                table: "RevaluationRun",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRun_WorkflowInstanceId",
                schema: "finance",
                table: "RevaluationRun",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RevaluationResult",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "RevaluationRunNumberSequence",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "RevaluationRun",
                schema: "finance");
        }
    }
}
