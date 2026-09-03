using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCycleCountPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CycleCountNumberSequence",
                schema: "inventory",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CycleCountNumberSequence", x => x.CompanyId);
                });

            migrationBuilder.CreateTable(
                name: "CycleCountPlan",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlannedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_CycleCountPlan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CycleCountTask",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CycleCountPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SystemQuantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    CountedQuantity = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    Variance = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RecountCount = table.Column<int>(type: "int", nullable: false),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CycleCountTask", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CycleCountTask_CycleCountPlan_CycleCountPlanId",
                        column: x => x.CycleCountPlanId,
                        principalSchema: "inventory",
                        principalTable: "CycleCountPlan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountPlan_Status",
                schema: "inventory",
                table: "CycleCountPlan",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountPlan_TenantId",
                schema: "inventory",
                table: "CycleCountPlan",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountPlan_WarehouseId",
                schema: "inventory",
                table: "CycleCountPlan",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountPlan_WorkflowInstanceId",
                schema: "inventory",
                table: "CycleCountPlan",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "UX_CycleCountPlan_Company_Code",
                schema: "inventory",
                table: "CycleCountPlan",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountTask_CycleCountPlanId",
                schema: "inventory",
                table: "CycleCountTask",
                column: "CycleCountPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_CycleCountTask_ProductId",
                schema: "inventory",
                table: "CycleCountTask",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CycleCountNumberSequence",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "CycleCountTask",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "CycleCountPlan",
                schema: "inventory");
        }
    }
}
