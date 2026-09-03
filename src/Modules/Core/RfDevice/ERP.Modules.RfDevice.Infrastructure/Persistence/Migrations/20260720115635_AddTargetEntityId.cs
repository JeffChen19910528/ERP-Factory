using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTargetEntityId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TargetEntityId",
                schema: "rf_device",
                table: "RfScanCommand",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfScanCommand_TargetEntityId",
                schema: "rf_device",
                table: "RfScanCommand",
                column: "TargetEntityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RfScanCommand_TargetEntityId",
                schema: "rf_device",
                table: "RfScanCommand");

            migrationBuilder.DropColumn(
                name: "TargetEntityId",
                schema: "rf_device",
                table: "RfScanCommand");
        }
    }
}
