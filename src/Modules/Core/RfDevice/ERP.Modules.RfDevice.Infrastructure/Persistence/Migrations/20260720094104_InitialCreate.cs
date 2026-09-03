using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rf_device");

            migrationBuilder.CreateTable(
                name: "RfDevice",
                schema: "rf_device",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DeviceType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AssignedToUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedToWarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_RfDevice", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfDeviceSession",
                schema: "rf_device",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastHeartbeatAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_RfDeviceSession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfScanCommand",
                schema: "rf_device",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientScanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RawValue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Symbology = table.Column<int>(type: "int", nullable: false),
                    TargetEntityType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_RfScanCommand", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfScanCommandField",
                schema: "rf_device",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RfScanCommandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfScanCommandField", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfScanCommandField_RfScanCommand_RfScanCommandId",
                        column: x => x.RfScanCommandId,
                        principalSchema: "rf_device",
                        principalTable: "RfScanCommand",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RfDevice_AssignedToUserId",
                schema: "rf_device",
                table: "RfDevice",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RfDevice_AssignedToWarehouseId",
                schema: "rf_device",
                table: "RfDevice",
                column: "AssignedToWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_RfDevice_Status",
                schema: "rf_device",
                table: "RfDevice",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RfDevice_TenantId",
                schema: "rf_device",
                table: "RfDevice",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_RfDevice_Company_DeviceCode",
                schema: "rf_device",
                table: "RfDevice",
                columns: new[] { "CompanyId", "DeviceCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfDeviceSession_DeviceId",
                schema: "rf_device",
                table: "RfDeviceSession",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_RfDeviceSession_Status",
                schema: "rf_device",
                table: "RfDeviceSession",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RfDeviceSession_TenantId",
                schema: "rf_device",
                table: "RfDeviceSession",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommand_Device_ClientScanId",
                schema: "rf_device",
                table: "RfScanCommand",
                columns: new[] { "DeviceId", "ClientScanId" });

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommand_SessionId",
                schema: "rf_device",
                table: "RfScanCommand",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommand_Status",
                schema: "rf_device",
                table: "RfScanCommand",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommand_TenantId",
                schema: "rf_device",
                table: "RfScanCommand",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommandField_RfScanCommandId",
                schema: "rf_device",
                table: "RfScanCommandField",
                column: "RfScanCommandId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RfDevice",
                schema: "rf_device");

            migrationBuilder.DropTable(
                name: "RfDeviceSession",
                schema: "rf_device");

            migrationBuilder.DropTable(
                name: "RfScanCommandField",
                schema: "rf_device");

            migrationBuilder.DropTable(
                name: "RfScanCommand",
                schema: "rf_device");
        }
    }
}
