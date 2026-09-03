using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierQuotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupplierQuotation",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RfqId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousSupplierQuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,8)", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    DeliveryLeadTimeDays = table.Column<int>(type: "int", nullable: false),
                    Incoterms = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaymentTerms = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_SupplierQuotation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupplierQuotationNumberSequence",
                schema: "purchase",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierQuotationNumberSequence", x => x.CompanyId);
                });

            migrationBuilder.CreateTable(
                name: "SupplierQuotationLine",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierQuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TaxProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LineTotal = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierQuotationLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierQuotationLine_SupplierQuotation_SupplierQuotationId",
                        column: x => x.SupplierQuotationId,
                        principalSchema: "purchase",
                        principalTable: "SupplierQuotation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_PreviousSupplierQuotationId",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "PreviousSupplierQuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_RfqId",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "RfqId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_Status",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_SupplierId",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_TenantId",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_ValidUntil",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "ValidUntil");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotation_WorkflowInstanceId",
                schema: "purchase",
                table: "SupplierQuotation",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "UX_SupplierQuotation_Company_Code",
                schema: "purchase",
                table: "SupplierQuotation",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierQuotationLine_SupplierQuotationId",
                schema: "purchase",
                table: "SupplierQuotationLine",
                column: "SupplierQuotationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierQuotationLine",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "SupplierQuotationNumberSequence",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "SupplierQuotation",
                schema: "purchase");
        }
    }
}
