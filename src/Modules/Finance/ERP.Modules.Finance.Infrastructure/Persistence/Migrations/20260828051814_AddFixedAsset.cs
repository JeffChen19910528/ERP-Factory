using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFixedAsset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetCategory",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AssetClass = table.Column<int>(type: "int", nullable: false),
                    AssetAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccumulatedDepreciationAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DepreciationExpenseAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DefaultUsefulLifeMonths = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_AssetCategory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FixedAsset",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AssetName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AssetCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcquisitionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AcquisitionCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    AdditionalCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CapitalizedCostAsPosted = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplierInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    WarehouseLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LocationDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CustodianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CurrencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CapitalizationVoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DisposalVoucherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DisposalDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DisposalProceeds = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    DisposalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RetirementDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RetirementReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PendingDisposalKind = table.Column<int>(type: "int", nullable: true),
                    PendingDisposalProceeds = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    PendingDisposalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PendingFiscalPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PendingPostingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PendingOffsetAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PendingGainLossAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_FixedAsset", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FixedAssetNumberSequence",
                schema: "finance",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedAssetNumberSequence", x => new { x.CompanyId, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "AssetStatusHistory",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: false),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetStatusHistory_FixedAsset_FixedAssetId",
                        column: x => x.FixedAssetId,
                        principalSchema: "finance",
                        principalTable: "FixedAsset",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssetTransferHistory",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransferDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FromLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ToLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FromDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromCustodianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ToCustodianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PerformedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetTransferHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetTransferHistory_FixedAsset_FixedAssetId",
                        column: x => x.FixedAssetId,
                        principalSchema: "finance",
                        principalTable: "FixedAsset",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssetValuationHistory",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValuationDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PreviousValue = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    NewValue = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    RevaluationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AppraisedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PerformedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetValuationHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetValuationHistory_FixedAsset_FixedAssetId",
                        column: x => x.FixedAssetId,
                        principalSchema: "finance",
                        principalTable: "FixedAsset",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_CompanyId",
                schema: "finance",
                table: "AssetCategory",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_CompanyId_CategoryCode",
                schema: "finance",
                table: "AssetCategory",
                columns: new[] { "CompanyId", "CategoryCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_Status",
                schema: "finance",
                table: "AssetCategory",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AssetCategory_TenantId",
                schema: "finance",
                table: "AssetCategory",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetStatusHistory_FixedAssetId",
                schema: "finance",
                table: "AssetStatusHistory",
                column: "FixedAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetTransferHistory_FixedAssetId",
                schema: "finance",
                table: "AssetTransferHistory",
                column: "FixedAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetValuationHistory_FixedAssetId",
                schema: "finance",
                table: "AssetValuationHistory",
                column: "FixedAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_AssetCategoryId",
                schema: "finance",
                table: "FixedAsset",
                column: "AssetCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_CompanyId",
                schema: "finance",
                table: "FixedAsset",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_CompanyId_AssetNumber",
                schema: "finance",
                table: "FixedAsset",
                columns: new[] { "CompanyId", "AssetNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_DepartmentId",
                schema: "finance",
                table: "FixedAsset",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_Status",
                schema: "finance",
                table: "FixedAsset",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_TenantId",
                schema: "finance",
                table: "FixedAsset",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedAsset_WorkflowInstanceId",
                schema: "finance",
                table: "FixedAsset",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetCategory",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "AssetStatusHistory",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "AssetTransferHistory",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "AssetValuationHistory",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "FixedAssetNumberSequence",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "FixedAsset",
                schema: "finance");
        }
    }
}
