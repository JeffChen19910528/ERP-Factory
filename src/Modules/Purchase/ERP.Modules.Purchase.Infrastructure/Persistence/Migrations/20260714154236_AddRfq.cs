using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRfq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Rfq",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PreviousRfqId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExpirationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_Rfq", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfqNumberSequence",
                schema: "purchase",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfqNumberSequence", x => x.CompanyId);
                });

            migrationBuilder.CreateTable(
                name: "RfqLine",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RfqId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfqLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfqLine_Rfq_RfqId",
                        column: x => x.RfqId,
                        principalSchema: "purchase",
                        principalTable: "Rfq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RfqSourceRequest",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RfqId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurchaseRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfqSourceRequest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfqSourceRequest_Rfq_RfqId",
                        column: x => x.RfqId,
                        principalSchema: "purchase",
                        principalTable: "Rfq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RfqSupplierInvitation",
                schema: "purchase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RfqId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvitedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfqSupplierInvitation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfqSupplierInvitation_Rfq_RfqId",
                        column: x => x.RfqId,
                        principalSchema: "purchase",
                        principalTable: "Rfq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rfq_ExpirationDate",
                schema: "purchase",
                table: "Rfq",
                column: "ExpirationDate");

            migrationBuilder.CreateIndex(
                name: "IX_Rfq_PreviousRfqId",
                schema: "purchase",
                table: "Rfq",
                column: "PreviousRfqId");

            migrationBuilder.CreateIndex(
                name: "IX_Rfq_Status",
                schema: "purchase",
                table: "Rfq",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Rfq_TenantId",
                schema: "purchase",
                table: "Rfq",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_Rfq_Company_Code",
                schema: "purchase",
                table: "Rfq",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfqLine_RfqId",
                schema: "purchase",
                table: "RfqLine",
                column: "RfqId");

            migrationBuilder.CreateIndex(
                name: "IX_RfqSourceRequest_PurchaseRequestId",
                schema: "purchase",
                table: "RfqSourceRequest",
                column: "PurchaseRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_RfqSourceRequest_RfqId",
                schema: "purchase",
                table: "RfqSourceRequest",
                column: "RfqId");

            migrationBuilder.CreateIndex(
                name: "IX_RfqSupplierInvitation_RfqId",
                schema: "purchase",
                table: "RfqSupplierInvitation",
                column: "RfqId");

            migrationBuilder.CreateIndex(
                name: "IX_RfqSupplierInvitation_SupplierId",
                schema: "purchase",
                table: "RfqSupplierInvitation",
                column: "SupplierId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RfqLine",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "RfqNumberSequence",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "RfqSourceRequest",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "RfqSupplierInvitation",
                schema: "purchase");

            migrationBuilder.DropTable(
                name: "Rfq",
                schema: "purchase");
        }
    }
}
