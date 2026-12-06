using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Supplier.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyNameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Supplier_Company_Name",
                schema: "master",
                table: "Supplier",
                columns: new[] { "CompanyId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Supplier_Company_Name",
                schema: "master",
                table: "Supplier");
        }
    }
}
