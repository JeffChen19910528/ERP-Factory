using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BudgetDefinition",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Scenario = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_BudgetDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BudgetVersion",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BudgetDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    CreatedFromVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BudgetVersion_BudgetDefinition_BudgetDefinitionId",
                        column: x => x.BudgetDefinitionId,
                        principalSchema: "finance",
                        principalTable: "BudgetDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BudgetLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BudgetVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CostCenter = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Project = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BudgetLine_BudgetVersion_BudgetVersionId",
                        column: x => x.BudgetVersionId,
                        principalSchema: "finance",
                        principalTable: "BudgetVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_CompanyId",
                schema: "finance",
                table: "BudgetDefinition",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_CompanyId_FiscalYearId_Name",
                schema: "finance",
                table: "BudgetDefinition",
                columns: new[] { "CompanyId", "FiscalYearId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_FiscalYearId",
                schema: "finance",
                table: "BudgetDefinition",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_Status",
                schema: "finance",
                table: "BudgetDefinition",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_TenantId",
                schema: "finance",
                table: "BudgetDefinition",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetDefinition_WorkflowInstanceId",
                schema: "finance",
                table: "BudgetDefinition",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetLine_AccountId",
                schema: "finance",
                table: "BudgetLine",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetLine_AccountId_FiscalPeriodId",
                schema: "finance",
                table: "BudgetLine",
                columns: new[] { "AccountId", "FiscalPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetLine_BudgetVersionId",
                schema: "finance",
                table: "BudgetLine",
                column: "BudgetVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetLine_DepartmentId",
                schema: "finance",
                table: "BudgetLine",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetLine_FiscalPeriodId",
                schema: "finance",
                table: "BudgetLine",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetVersion_BudgetDefinitionId",
                schema: "finance",
                table: "BudgetVersion",
                column: "BudgetDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetVersion_BudgetDefinitionId_VersionNumber",
                schema: "finance",
                table: "BudgetVersion",
                columns: new[] { "BudgetDefinitionId", "VersionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetVersion_IsCurrent",
                schema: "finance",
                table: "BudgetVersion",
                column: "IsCurrent");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BudgetLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BudgetVersion",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BudgetDefinition",
                schema: "finance");
        }
    }
}
