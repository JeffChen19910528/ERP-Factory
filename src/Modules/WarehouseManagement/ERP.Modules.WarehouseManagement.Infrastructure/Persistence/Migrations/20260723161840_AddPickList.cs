using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPickList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PickList",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PickingStrategy = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_PickList", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PickListLine",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PickListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedQuantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    PickedQuantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    SuggestedBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDirected = table.Column<bool>(type: "bit", nullable: false),
                    WarehouseTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineStatus = table.Column<int>(type: "int", nullable: false),
                    ConfirmedBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConfirmedLotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedBatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedSerialNumbers = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ShortPickReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ExceptionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PickListLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PickListLine_PickList_PickListId",
                        column: x => x.PickListId,
                        principalSchema: "warehouse_management",
                        principalTable: "PickList",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PickList_Status",
                schema: "warehouse_management",
                table: "PickList",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PickList_TenantId",
                schema: "warehouse_management",
                table: "PickList",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_PickList_ShipmentId",
                schema: "warehouse_management",
                table: "PickList",
                column: "ShipmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PickListLine_LineStatus",
                schema: "warehouse_management",
                table: "PickListLine",
                column: "LineStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PickListLine_PickListId",
                schema: "warehouse_management",
                table: "PickListLine",
                column: "PickListId");

            migrationBuilder.CreateIndex(
                name: "IX_PickListLine_ShipmentLineId",
                schema: "warehouse_management",
                table: "PickListLine",
                column: "ShipmentLineId");

            migrationBuilder.CreateIndex(
                name: "UX_PickListLine_WarehouseTaskId",
                schema: "warehouse_management",
                table: "PickListLine",
                column: "WarehouseTaskId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PickListLine",
                schema: "warehouse_management");

            migrationBuilder.DropTable(
                name: "PickList",
                schema: "warehouse_management");
        }
    }
}
