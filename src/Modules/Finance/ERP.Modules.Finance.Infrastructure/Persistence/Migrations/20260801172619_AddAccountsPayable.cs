using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountsPayable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupplierInvoice",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GoodsReceiptId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PayableAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    MatchStatus = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_SupplierInvoice", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupplierNote",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NoteNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NoteType = table.Column<int>(type: "int", nullable: false),
                    SupplierInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_SupplierNote", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupplierInvoiceLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierInvoiceLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierInvoiceLine_SupplierInvoice_SupplierInvoiceId",
                        column: x => x.SupplierInvoiceId,
                        principalSchema: "finance",
                        principalTable: "SupplierInvoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupplierNoteLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierNoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierNoteLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierNoteLine_SupplierNote_SupplierNoteId",
                        column: x => x.SupplierNoteId,
                        principalSchema: "finance",
                        principalTable: "SupplierNote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_CompanyId",
                schema: "finance",
                table: "SupplierInvoice",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_CompanyId_InvoiceNumber",
                schema: "finance",
                table: "SupplierInvoice",
                columns: new[] { "CompanyId", "InvoiceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_DueDate",
                schema: "finance",
                table: "SupplierInvoice",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_Status",
                schema: "finance",
                table: "SupplierInvoice",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_SupplierId",
                schema: "finance",
                table: "SupplierInvoice",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_TenantId",
                schema: "finance",
                table: "SupplierInvoice",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoice_WorkflowInstanceId",
                schema: "finance",
                table: "SupplierInvoice",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoiceLine_AccountId",
                schema: "finance",
                table: "SupplierInvoiceLine",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoiceLine_SupplierInvoiceId",
                schema: "finance",
                table: "SupplierInvoiceLine",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_CompanyId",
                schema: "finance",
                table: "SupplierNote",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_CompanyId_NoteNumber",
                schema: "finance",
                table: "SupplierNote",
                columns: new[] { "CompanyId", "NoteNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_Status",
                schema: "finance",
                table: "SupplierNote",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_SupplierInvoiceId",
                schema: "finance",
                table: "SupplierNote",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_TenantId",
                schema: "finance",
                table: "SupplierNote",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNote_WorkflowInstanceId",
                schema: "finance",
                table: "SupplierNote",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNoteLine_AccountId",
                schema: "finance",
                table: "SupplierNoteLine",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierNoteLine_SupplierNoteId",
                schema: "finance",
                table: "SupplierNoteLine",
                column: "SupplierNoteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierInvoiceLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "SupplierNoteLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "SupplierInvoice",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "SupplierNote",
                schema: "finance");
        }
    }
}
