using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Product.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyNameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Product_Company_Name",
                schema: "master",
                table: "Product",
                columns: new[] { "CompanyId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Product_Company_Name",
                schema: "master",
                table: "Product");
        }
    }
}
