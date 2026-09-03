using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerPriceQuantityBreakAndCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "sales",
                table: "CustomerPrice",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "MinQuantity",
                schema: "sales",
                table: "CustomerPrice",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPrice_Customer_Product_Currency_MinQuantity",
                schema: "sales",
                table: "CustomerPrice",
                columns: new[] { "CustomerId", "ProductId", "CurrencyId", "MinQuantity" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CustomerPrice_Customer_Product_Currency_MinQuantity",
                schema: "sales",
                table: "CustomerPrice");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "sales",
                table: "CustomerPrice");

            migrationBuilder.DropColumn(
                name: "MinQuantity",
                schema: "sales",
                table: "CustomerPrice");
        }
    }
}
