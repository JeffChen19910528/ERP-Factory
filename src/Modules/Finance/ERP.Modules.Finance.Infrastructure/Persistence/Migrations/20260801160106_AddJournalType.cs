using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddJournalType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "JournalType",
                schema: "finance",
                table: "JournalEntry",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_JournalType",
                schema: "finance",
                table: "JournalEntry",
                column: "JournalType");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JournalEntry_JournalType",
                schema: "finance",
                table: "JournalEntry");

            migrationBuilder.DropColumn(
                name: "JournalType",
                schema: "finance",
                table: "JournalEntry");
        }
    }
}
