using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountsReceivable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerInvoice",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReceivableAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    MatchStatus = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReceivedAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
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
                    table.PrimaryKey("PK_CustomerInvoice", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerNote",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NoteNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NoteType = table.Column<int>(type: "int", nullable: false),
                    CustomerInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_CustomerNote", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerInvoiceLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerInvoiceLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerInvoiceLine_CustomerInvoice_CustomerInvoiceId",
                        column: x => x.CustomerInvoiceId,
                        principalSchema: "finance",
                        principalTable: "CustomerInvoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerNoteLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerNoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerNoteLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerNoteLine_CustomerNote_CustomerNoteId",
                        column: x => x.CustomerNoteId,
                        principalSchema: "finance",
                        principalTable: "CustomerNote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_CompanyId",
                schema: "finance",
                table: "CustomerInvoice",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_CompanyId_InvoiceNumber",
                schema: "finance",
                table: "CustomerInvoice",
                columns: new[] { "CompanyId", "InvoiceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_CustomerId",
                schema: "finance",
                table: "CustomerInvoice",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_DueDate",
                schema: "finance",
                table: "CustomerInvoice",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_Status",
                schema: "finance",
                table: "CustomerInvoice",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_TenantId",
                schema: "finance",
                table: "CustomerInvoice",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoice_WorkflowInstanceId",
                schema: "finance",
                table: "CustomerInvoice",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoiceLine_AccountId",
                schema: "finance",
                table: "CustomerInvoiceLine",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerInvoiceLine_CustomerInvoiceId",
                schema: "finance",
                table: "CustomerInvoiceLine",
                column: "CustomerInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_CompanyId",
                schema: "finance",
                table: "CustomerNote",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_CompanyId_NoteNumber",
                schema: "finance",
                table: "CustomerNote",
                columns: new[] { "CompanyId", "NoteNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_CustomerInvoiceId",
                schema: "finance",
                table: "CustomerNote",
                column: "CustomerInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_Status",
                schema: "finance",
                table: "CustomerNote",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_TenantId",
                schema: "finance",
                table: "CustomerNote",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNote_WorkflowInstanceId",
                schema: "finance",
                table: "CustomerNote",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNoteLine_AccountId",
                schema: "finance",
                table: "CustomerNoteLine",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNoteLine_CustomerNoteId",
                schema: "finance",
                table: "CustomerNoteLine",
                column: "CustomerNoteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerInvoiceLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CustomerNoteLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CustomerInvoice",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CustomerNote",
                schema: "finance");
        }
    }
}
