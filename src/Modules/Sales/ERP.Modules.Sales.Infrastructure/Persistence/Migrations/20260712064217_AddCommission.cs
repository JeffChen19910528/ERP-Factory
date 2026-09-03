using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCommission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommissionCalculation",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalesOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalespersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommissionPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderTotal = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ComputedAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_CommissionCalculation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommissionPlan",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SalespersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SalespersonCategory = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    TiersCsv = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RuleDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_CommissionPlan", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommissionCalculation_CommissionPlanId",
                schema: "sales",
                table: "CommissionCalculation",
                column: "CommissionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionCalculation_SalesOrderId",
                schema: "sales",
                table: "CommissionCalculation",
                column: "SalesOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommissionCalculation_SalespersonId",
                schema: "sales",
                table: "CommissionCalculation",
                column: "SalespersonId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionCalculation_Status",
                schema: "sales",
                table: "CommissionCalculation",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionCalculation_TenantId",
                schema: "sales",
                table: "CommissionCalculation",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_Code",
                schema: "sales",
                table: "CommissionPlan",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_PreviousVersionId",
                schema: "sales",
                table: "CommissionPlan",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_RuleDefinitionId",
                schema: "sales",
                table: "CommissionPlan",
                column: "RuleDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_SalespersonId",
                schema: "sales",
                table: "CommissionPlan",
                column: "SalespersonId");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_Status",
                schema: "sales",
                table: "CommissionPlan",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CommissionPlan_TenantId",
                schema: "sales",
                table: "CommissionPlan",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommissionCalculation",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "CommissionPlan",
                schema: "sales");
        }
    }
}
