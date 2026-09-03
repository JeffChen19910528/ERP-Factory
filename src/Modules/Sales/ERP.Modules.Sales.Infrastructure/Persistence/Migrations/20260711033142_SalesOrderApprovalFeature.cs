using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SalesOrderApprovalFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesOrder_WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.CreateTable(
                name: "SalesOrderApproval",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalesOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrentLevel = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_SalesOrderApproval", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ApprovalHistoryEntry",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalesOrderApprovalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StepNumber = table.Column<int>(type: "int", nullable: true),
                    ApproverId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: false),
                    NewStatus = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalHistoryEntry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalHistoryEntry_SalesOrderApproval_SalesOrderApprovalId",
                        column: x => x.SalesOrderApprovalId,
                        principalSchema: "sales",
                        principalTable: "SalesOrderApproval",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApprovalStep",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalesOrderApprovalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StepNumber = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    ApproverRole = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedApproverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedByApproverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalStep", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalStep_SalesOrderApproval_SalesOrderApprovalId",
                        column: x => x.SalesOrderApprovalId,
                        principalSchema: "sales",
                        principalTable: "SalesOrderApproval",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalHistoryEntry_SalesOrderApprovalId",
                schema: "sales",
                table: "ApprovalHistoryEntry",
                column: "SalesOrderApprovalId");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalStep_Approval_StepNumber",
                schema: "sales",
                table: "ApprovalStep",
                columns: new[] { "SalesOrderApprovalId", "StepNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderApproval_CompanyId",
                schema: "sales",
                table: "SalesOrderApproval",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderApproval_Status",
                schema: "sales",
                table: "SalesOrderApproval",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderApproval_WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrderApproval",
                column: "WorkflowInstanceId");

            migrationBuilder.CreateIndex(
                name: "UX_SalesOrderApproval_SalesOrderId",
                schema: "sales",
                table: "SalesOrderApproval",
                column: "SalesOrderId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovalHistoryEntry",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "ApprovalStep",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "SalesOrderApproval",
                schema: "sales");

            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_WorkflowInstanceId",
                schema: "sales",
                table: "SalesOrder",
                column: "WorkflowInstanceId");
        }
    }
}
