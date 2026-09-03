using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Renames the original AccountType column (mid-tier grouping under AccountGroup) to
            // AccountCategory (Amendment 2026-07-25) - every existing row's original AccountType value
            // becomes its AccountCategory value unchanged, no data loss.
            migrationBuilder.RenameColumn(
                name: "AccountType",
                schema: "finance",
                table: "Account",
                newName: "AccountCategory");

            // A new, more granular AccountType now sits one tier below AccountCategory. A real production
            // system would require a one-time data-migration default for this new column (not needed here -
            // JSONL is the only pre-existing "data").
            migrationBuilder.AddColumn<int>(
                name: "AccountType",
                schema: "finance",
                table: "Account",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountType",
                schema: "finance",
                table: "Account");

            migrationBuilder.RenameColumn(
                name: "AccountCategory",
                schema: "finance",
                table: "Account",
                newName: "AccountType");
        }
    }
}
