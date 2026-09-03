using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCrossDockTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrossDockHistoryEntry",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrossDockTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrossDockHistoryEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrossDockTask",
                schema: "warehouse_management",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationBinId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsSourceBinConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    IsItemConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    IsDestinationBinConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ConfirmedLotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedBatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ConfirmedSerialNumbers = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ExceptionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SourceReferenceType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourceReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DemandReferenceType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DemandReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_CrossDockTask", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrossDockHistoryEntry_CrossDockTaskId",
                schema: "warehouse_management",
                table: "CrossDockHistoryEntry",
                column: "CrossDockTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_CrossDockTask_Status",
                schema: "warehouse_management",
                table: "CrossDockTask",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CrossDockTask_TenantId",
                schema: "warehouse_management",
                table: "CrossDockTask",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_CrossDockTask_WarehouseTaskId",
                schema: "warehouse_management",
                table: "CrossDockTask",
                column: "WarehouseTaskId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrossDockHistoryEntry",
                schema: "warehouse_management");

            migrationBuilder.DropTable(
                name: "CrossDockTask",
                schema: "warehouse_management");
        }
    }
}
