using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxPosting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TaxProfileId",
                schema: "finance",
                table: "SupplierInvoiceLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TaxProfileId",
                schema: "finance",
                table: "CustomerInvoiceLine",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaxAccountMapping",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_TaxAccountMapping", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxPosting",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostingNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    SourceReferenceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SourceReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TaxRate = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    TaxableAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TaxAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalVoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SkipReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AdjustmentOfTaxPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AdjustmentReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TaxSettlementId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PostedIdempotencyKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_TaxPosting", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxPostingNumberSequence",
                schema: "finance",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxPostingNumberSequence", x => new { x.CompanyId, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "TaxSettlement",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SettlementNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SettlementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalInputTax = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TotalOutputTax = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ClearingAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IncludedTaxPostingIdsCsv = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalVoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_TaxSettlement", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxSettlementNumberSequence",
                schema: "finance",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxSettlementNumberSequence", x => new { x.CompanyId, x.Year });
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaxAccountMapping_CompanyId",
                schema: "finance",
                table: "TaxAccountMapping",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxAccountMapping_TenantId",
                schema: "finance",
                table: "TaxAccountMapping",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_TaxAccountMapping_Company_TaxProfile_Direction",
                schema: "finance",
                table: "TaxAccountMapping",
                columns: new[] { "CompanyId", "TaxProfileId", "Direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_CompanyId",
                schema: "finance",
                table: "TaxPosting",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_CompanyId_PostingNumber",
                schema: "finance",
                table: "TaxPosting",
                columns: new[] { "CompanyId", "PostingNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_FiscalPeriodId",
                schema: "finance",
                table: "TaxPosting",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_SourceReference",
                schema: "finance",
                table: "TaxPosting",
                columns: new[] { "SourceReferenceType", "SourceReferenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_Status",
                schema: "finance",
                table: "TaxPosting",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_TaxSettlementId",
                schema: "finance",
                table: "TaxPosting",
                column: "TaxSettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxPosting_TenantId",
                schema: "finance",
                table: "TaxPosting",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_TaxPosting_Company_PostedIdempotencyKey",
                schema: "finance",
                table: "TaxPosting",
                columns: new[] { "CompanyId", "PostedIdempotencyKey" },
                unique: true,
                filter: "[PostedIdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSettlement_CompanyId",
                schema: "finance",
                table: "TaxSettlement",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSettlement_CompanyId_SettlementNumber",
                schema: "finance",
                table: "TaxSettlement",
                columns: new[] { "CompanyId", "SettlementNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxSettlement_FiscalPeriodId",
                schema: "finance",
                table: "TaxSettlement",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSettlement_Status",
                schema: "finance",
                table: "TaxSettlement",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TaxSettlement_TenantId",
                schema: "finance",
                table: "TaxSettlement",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaxAccountMapping",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "TaxPosting",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "TaxPostingNumberSequence",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "TaxSettlement",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "TaxSettlementNumberSequence",
                schema: "finance");

            migrationBuilder.DropColumn(
                name: "TaxProfileId",
                schema: "finance",
                table: "SupplierInvoiceLine");

            migrationBuilder.DropColumn(
                name: "TaxProfileId",
                schema: "finance",
                table: "CustomerInvoiceLine");
        }
    }
}
