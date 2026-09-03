using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashAccount",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AccountName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CashAccountType = table.Column<int>(type: "int", nullable: false),
                    LinkedGlAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Custodian = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_CashAccount", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CashPeriodClosing",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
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
                    table.PrimaryKey("PK_CashPeriodClosing", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CashReconciliation",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    StatementBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_CashReconciliation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CashTransaction",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CounterpartAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CounterpartCashAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransferGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceReferenceType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourceReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CashReconciliationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsIncrease = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_CashTransaction", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CashReconciliationLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashReconciliationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SignedAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Cleared = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashReconciliationLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashReconciliationLine_CashReconciliation_CashReconciliationId",
                        column: x => x.CashReconciliationId,
                        principalSchema: "finance",
                        principalTable: "CashReconciliation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_CompanyId",
                schema: "finance",
                table: "CashAccount",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_CompanyId_AccountCode",
                schema: "finance",
                table: "CashAccount",
                columns: new[] { "CompanyId", "AccountCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_LinkedGlAccountId",
                schema: "finance",
                table: "CashAccount",
                column: "LinkedGlAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_TenantId",
                schema: "finance",
                table: "CashAccount",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CashPeriodClosing_CompanyId",
                schema: "finance",
                table: "CashPeriodClosing",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashPeriodClosing_CompanyId_CashAccountId_FiscalPeriodId",
                schema: "finance",
                table: "CashPeriodClosing",
                columns: new[] { "CompanyId", "CashAccountId", "FiscalPeriodId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashPeriodClosing_TenantId",
                schema: "finance",
                table: "CashPeriodClosing",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliation_CashAccountId",
                schema: "finance",
                table: "CashReconciliation",
                column: "CashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliation_CompanyId",
                schema: "finance",
                table: "CashReconciliation",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliation_Status",
                schema: "finance",
                table: "CashReconciliation",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliation_TenantId",
                schema: "finance",
                table: "CashReconciliation",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliationLine_CashReconciliationId",
                schema: "finance",
                table: "CashReconciliationLine",
                column: "CashReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_CashReconciliationLine_CashTransactionId",
                schema: "finance",
                table: "CashReconciliationLine",
                column: "CashTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_CashAccountId",
                schema: "finance",
                table: "CashTransaction",
                column: "CashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_CashReconciliationId",
                schema: "finance",
                table: "CashTransaction",
                column: "CashReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_CompanyId",
                schema: "finance",
                table: "CashTransaction",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_CompanyId_TransactionNumber",
                schema: "finance",
                table: "CashTransaction",
                columns: new[] { "CompanyId", "TransactionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_Status",
                schema: "finance",
                table: "CashTransaction",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TenantId",
                schema: "finance",
                table: "CashTransaction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TransferGroupId",
                schema: "finance",
                table: "CashTransaction",
                column: "TransferGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_WorkflowInstanceId",
                schema: "finance",
                table: "CashTransaction",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CashAccount",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CashPeriodClosing",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CashReconciliationLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CashTransaction",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "CashReconciliation",
                schema: "finance");
        }
    }
}
