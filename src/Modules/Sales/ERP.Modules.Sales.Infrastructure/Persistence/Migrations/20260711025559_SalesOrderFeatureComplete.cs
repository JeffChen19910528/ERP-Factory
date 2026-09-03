using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SalesOrderFeatureComplete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DocumentDiscountPercentage",
                schema: "sales",
                table: "SalesOrder",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "PriceListId",
                schema: "sales",
                table: "SalesOrder",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "DocumentDiscountPercentage",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "PriceListId",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder");
        }
    }
}
