using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "warehouse_management");

            migrationBuilder.CreateTable(
                name: "Bin",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ZoneCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AisleCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RackCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ShelfCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BinType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CapacityMaxQuantity = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    CapacityUnitOfMeasure = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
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
                    table.PrimaryKey("PK_Bin", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bin_AisleCode",
                schema: "warehouse_management",
                table: "Bin",
                column: "AisleCode");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_BinType",
                schema: "warehouse_management",
                table: "Bin",
                column: "BinType");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_RackCode",
                schema: "warehouse_management",
                table: "Bin",
                column: "RackCode");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_ShelfCode",
                schema: "warehouse_management",
                table: "Bin",
                column: "ShelfCode");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_Status",
                schema: "warehouse_management",
                table: "Bin",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_TenantId",
                schema: "warehouse_management",
                table: "Bin",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_WarehouseId",
                schema: "warehouse_management",
                table: "Bin",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_Bin_ZoneCode",
                schema: "warehouse_management",
                table: "Bin",
                column: "ZoneCode");

            migrationBuilder.CreateIndex(
                name: "UX_Bin_Company_Warehouse_Code",
                schema: "warehouse_management",
                table: "Bin",
                columns: new[] { "CompanyId", "WarehouseId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bin",
                schema: "warehouse_management");
        }
    }
}
