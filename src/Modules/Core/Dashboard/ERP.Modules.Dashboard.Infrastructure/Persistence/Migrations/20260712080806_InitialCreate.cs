using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Dashboard.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dashboard");

            migrationBuilder.CreateTable(
                name: "DashboardDefinition",
                schema: "dashboard",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LayoutJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequiredPermission = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DashboardWidget",
                schema: "dashboard",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DashboardDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WidgetType = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ValueColumn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Aggregation = table.Column<int>(type: "int", nullable: true),
                    ComparePriorPeriod = table.Column<bool>(type: "bit", nullable: false),
                    ChartType = table.Column<int>(type: "int", nullable: true),
                    LabelColumn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Row = table.Column<int>(type: "int", nullable: false),
                    Column = table.Column<int>(type: "int", nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    RefreshIntervalSeconds = table.Column<int>(type: "int", nullable: true),
                    DrillDownTargetType = table.Column<int>(type: "int", nullable: false),
                    DrillDownTargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardWidget", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DashboardWidget_DashboardDefinition_DashboardDefinitionId",
                        column: x => x.DashboardDefinitionId,
                        principalSchema: "dashboard",
                        principalTable: "DashboardDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DashboardWidgetParameterValue",
                schema: "dashboard",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DashboardWidgetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardWidgetParameterValue", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DashboardWidgetParameterValue_DashboardWidget_DashboardWidgetId",
                        column: x => x.DashboardWidgetId,
                        principalSchema: "dashboard",
                        principalTable: "DashboardWidget",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DashboardWidgetSeriesColumn",
                schema: "dashboard",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DashboardWidgetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ColumnName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SeriesLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardWidgetSeriesColumn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DashboardWidgetSeriesColumn_DashboardWidget_DashboardWidgetId",
                        column: x => x.DashboardWidgetId,
                        principalSchema: "dashboard",
                        principalTable: "DashboardWidget",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DashboardDefinition_Tenant_Category_Status",
                schema: "dashboard",
                table: "DashboardDefinition",
                columns: new[] { "TenantId", "Category", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_DashboardDefinition_Tenant_Code",
                schema: "dashboard",
                table: "DashboardDefinition",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DashboardWidget_DashboardDefinitionId",
                schema: "dashboard",
                table: "DashboardWidget",
                column: "DashboardDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_DashboardWidgetParameterValue_DashboardWidgetId",
                schema: "dashboard",
                table: "DashboardWidgetParameterValue",
                column: "DashboardWidgetId");

            migrationBuilder.CreateIndex(
                name: "IX_DashboardWidgetSeriesColumn_DashboardWidgetId",
                schema: "dashboard",
                table: "DashboardWidgetSeriesColumn",
                column: "DashboardWidgetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DashboardWidgetParameterValue",
                schema: "dashboard");

            migrationBuilder.DropTable(
                name: "DashboardWidgetSeriesColumn",
                schema: "dashboard");

            migrationBuilder.DropTable(
                name: "DashboardWidget",
                schema: "dashboard");

            migrationBuilder.DropTable(
                name: "DashboardDefinition",
                schema: "dashboard");
        }
    }
}
