using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryFinanceReadiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostLayer",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostingPolicy",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostAdjustment",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostLayer");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostingPolicy");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "inventory",
                table: "CostAdjustment");
        }
    }
}
