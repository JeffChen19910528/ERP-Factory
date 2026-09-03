using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WarehouseTask",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaskType = table.Column<int>(type: "int", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SerialNumbers = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SourceBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DestinationBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedToUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedToUserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourceReferenceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SourceReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_WarehouseTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseTaskHistoryEntry",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseTaskHistoryEntry", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_AssignedToUserId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_CompanyId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_DestinationBinId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "DestinationBinId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_Priority",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_ProductId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_SourceBinId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "SourceBinId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_Status",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_TaskType",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "TaskType");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_TenantId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTask_WarehouseId",
                schema: "warehouse_management",
                table: "WarehouseTask",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseTaskHistoryEntry_WarehouseTaskId",
                schema: "warehouse_management",
                table: "WarehouseTaskHistoryEntry",
                column: "WarehouseTaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WarehouseTask",
                schema: "warehouse_management");

            migrationBuilder.DropTable(
                name: "WarehouseTaskHistoryEntry",
                schema: "warehouse_management");
        }
    }
}
