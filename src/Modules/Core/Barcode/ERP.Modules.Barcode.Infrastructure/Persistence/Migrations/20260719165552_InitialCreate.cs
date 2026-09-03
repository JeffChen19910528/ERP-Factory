using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Barcode.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "barcode");

            migrationBuilder.CreateTable(
                name: "BarcodeDefinition",
                schema: "barcode",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    BarcodeTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_BarcodeDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BarcodeTemplate",
                schema: "barcode",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Symbology = table.Column<int>(type: "int", nullable: false),
                    FormatPattern = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Remark = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_BarcodeTemplate", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gs1ElementDefinition",
                schema: "barcode",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BarcodeTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationIdentifier = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    IsFixedLength = table.Column<bool>(type: "bit", nullable: false),
                    FixedLength = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gs1ElementDefinition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gs1ElementDefinition_BarcodeTemplate_BarcodeTemplateId",
                        column: x => x.BarcodeTemplateId,
                        principalSchema: "barcode",
                        principalTable: "BarcodeTemplate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeDefinition_BarcodeTemplateId",
                schema: "barcode",
                table: "BarcodeDefinition",
                column: "BarcodeTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeDefinition_Company_EntityType",
                schema: "barcode",
                table: "BarcodeDefinition",
                columns: new[] { "CompanyId", "EntityType" });

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeDefinition_TenantId",
                schema: "barcode",
                table: "BarcodeDefinition",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeTemplate_Company_Name",
                schema: "barcode",
                table: "BarcodeTemplate",
                columns: new[] { "CompanyId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeTemplate_Status",
                schema: "barcode",
                table: "BarcodeTemplate",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeTemplate_Symbology",
                schema: "barcode",
                table: "BarcodeTemplate",
                column: "Symbology");

            migrationBuilder.CreateIndex(
                name: "IX_BarcodeTemplate_TenantId",
                schema: "barcode",
                table: "BarcodeTemplate",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Gs1ElementDefinition_BarcodeTemplateId",
                schema: "barcode",
                table: "Gs1ElementDefinition",
                column: "BarcodeTemplateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarcodeDefinition",
                schema: "barcode");

            migrationBuilder.DropTable(
                name: "Gs1ElementDefinition",
                schema: "barcode");

            migrationBuilder.DropTable(
                name: "BarcodeTemplate",
                schema: "barcode");
        }
    }
}
