using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Wave",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_Wave", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WaveHistoryEntry",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaveHistoryEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WaveLine",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PickListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaveLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WaveLine_Wave_WaveId",
                        column: x => x.WaveId,
                        principalSchema: "warehouse_management",
                        principalTable: "Wave",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Wave_Status",
                schema: "warehouse_management",
                table: "Wave",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Wave_TenantId",
                schema: "warehouse_management",
                table: "Wave",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Wave_WarehouseId",
                schema: "warehouse_management",
                table: "Wave",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_WaveHistoryEntry_WaveId",
                schema: "warehouse_management",
                table: "WaveHistoryEntry",
                column: "WaveId");

            migrationBuilder.CreateIndex(
                name: "IX_WaveLine_PickListId",
                schema: "warehouse_management",
                table: "WaveLine",
                column: "PickListId");

            migrationBuilder.CreateIndex(
                name: "IX_WaveLine_WaveId",
                schema: "warehouse_management",
                table: "WaveLine",
                column: "WaveId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WaveHistoryEntry",
                schema: "warehouse_management");

            migrationBuilder.DropTable(
                name: "WaveLine",
                schema: "warehouse_management");

            migrationBuilder.DropTable(
                name: "Wave",
                schema: "warehouse_management");
        }
    }
}
