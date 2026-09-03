using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBankManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BankAccount",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AccountName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BranchName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Iban = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SwiftCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    LinkedGlAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    OpeningBalanceDate = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("PK_BankAccount", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankPeriodClosing",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_BankPeriodClosing", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankReconciliation",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_BankReconciliation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankStatement",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ImportSourceHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ImportedFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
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
                    table.PrimaryKey("PK_BankStatement", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankTransaction",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CounterpartAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CounterpartBankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransferGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceReferenceType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourceReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BankStatementLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_BankTransaction", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankReconciliationLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankReconciliationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankStatementLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MatchType = table.Column<int>(type: "int", nullable: true),
                    Cleared = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankReconciliationLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankReconciliationLine_BankReconciliation_BankReconciliationId",
                        column: x => x.BankReconciliationId,
                        principalSchema: "finance",
                        principalTable: "BankReconciliation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankStatementLine",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankStatementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BankAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ExternalReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LineHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    MatchedBankTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MatchStatus = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankStatementLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankStatementLine_BankStatement_BankStatementId",
                        column: x => x.BankStatementId,
                        principalSchema: "finance",
                        principalTable: "BankStatement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankAccount_CompanyId",
                schema: "finance",
                table: "BankAccount",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccount_CompanyId_AccountCode",
                schema: "finance",
                table: "BankAccount",
                columns: new[] { "CompanyId", "AccountCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankAccount_LinkedGlAccountId",
                schema: "finance",
                table: "BankAccount",
                column: "LinkedGlAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccount_TenantId",
                schema: "finance",
                table: "BankAccount",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankPeriodClosing_CompanyId",
                schema: "finance",
                table: "BankPeriodClosing",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankPeriodClosing_CompanyId_BankAccountId_FiscalPeriodId",
                schema: "finance",
                table: "BankPeriodClosing",
                columns: new[] { "CompanyId", "BankAccountId", "FiscalPeriodId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankPeriodClosing_TenantId",
                schema: "finance",
                table: "BankPeriodClosing",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_BankAccountId",
                schema: "finance",
                table: "BankReconciliation",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_CompanyId",
                schema: "finance",
                table: "BankReconciliation",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_StatementId",
                schema: "finance",
                table: "BankReconciliation",
                column: "StatementId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_Status",
                schema: "finance",
                table: "BankReconciliation",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_TenantId",
                schema: "finance",
                table: "BankReconciliation",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliationLine_BankReconciliationId",
                schema: "finance",
                table: "BankReconciliationLine",
                column: "BankReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliationLine_BankStatementLineId",
                schema: "finance",
                table: "BankReconciliationLine",
                column: "BankStatementLineId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliationLine_BankTransactionId",
                schema: "finance",
                table: "BankReconciliationLine",
                column: "BankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatement_BankAccountId",
                schema: "finance",
                table: "BankStatement",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatement_CompanyId",
                schema: "finance",
                table: "BankStatement",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatement_CompanyId_BankAccountId_ImportSourceHash",
                schema: "finance",
                table: "BankStatement",
                columns: new[] { "CompanyId", "BankAccountId", "ImportSourceHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankStatement_TenantId",
                schema: "finance",
                table: "BankStatement",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_BankAccountId_LineHash",
                schema: "finance",
                table: "BankStatementLine",
                columns: new[] { "BankAccountId", "LineHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_BankStatementId",
                schema: "finance",
                table: "BankStatementLine",
                column: "BankStatementId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLine_MatchedBankTransactionId",
                schema: "finance",
                table: "BankStatementLine",
                column: "MatchedBankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_BankAccountId",
                schema: "finance",
                table: "BankTransaction",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_BankStatementLineId",
                schema: "finance",
                table: "BankTransaction",
                column: "BankStatementLineId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_CompanyId",
                schema: "finance",
                table: "BankTransaction",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_CompanyId_TransactionNumber",
                schema: "finance",
                table: "BankTransaction",
                columns: new[] { "CompanyId", "TransactionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_Status",
                schema: "finance",
                table: "BankTransaction",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_TenantId",
                schema: "finance",
                table: "BankTransaction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_TransferGroupId",
                schema: "finance",
                table: "BankTransaction",
                column: "TransferGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransaction_WorkflowInstanceId",
                schema: "finance",
                table: "BankTransaction",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankAccount",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankPeriodClosing",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankReconciliationLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankStatementLine",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankTransaction",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankReconciliation",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "BankStatement",
                schema: "finance");
        }
    }
}
