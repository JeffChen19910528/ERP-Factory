using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuotationWorkflowInstanceId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "Quotation",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quotation_WorkflowInstanceId",
                schema: "sales",
                table: "Quotation",
                column: "WorkflowInstanceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Quotation_WorkflowInstanceId",
                schema: "sales",
                table: "Quotation");

            migrationBuilder.DropColumn(
                name: "WorkflowInstanceId",
                schema: "sales",
                table: "Quotation");
        }
    }
}
