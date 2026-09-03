using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPutAwayTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PutAwayTask",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Strategy = table.Column<int>(type: "int", nullable: false),
                    SuggestedBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDirected = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ConfirmedBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsItemConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ConfirmedLotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedBatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedSerialNumbers = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ExceptionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_PutAwayTask", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PutAwayTask_Status",
                schema: "warehouse_management",
                table: "PutAwayTask",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PutAwayTask_TenantId",
                schema: "warehouse_management",
                table: "PutAwayTask",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_PutAwayTask_WarehouseTaskId",
                schema: "warehouse_management",
                table: "PutAwayTask",
                column: "WarehouseTaskId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PutAwayTask",
                schema: "warehouse_management");
        }
    }
}
