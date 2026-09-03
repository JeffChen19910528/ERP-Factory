using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesReturnWorkflowAndWarehouse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                schema: "sales",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesReturn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturn_WorkflowInstanceId",
                schema: "sales",
                table: "SalesReturn",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesReturn_WorkflowInstanceId",
                schema: "sales",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                schema: "sales",
                table: "SalesReturn");

            migrationBuilder.DropColumn(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesReturn");
        }
    }
}
