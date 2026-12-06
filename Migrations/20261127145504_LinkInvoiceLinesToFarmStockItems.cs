using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class LinkInvoiceLinesToFarmStockItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FarmStockItemId",
                table: "InvoiceLines",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_FarmStockItemId",
                table: "InvoiceLines",
                column: "FarmStockItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceLines_FarmStockItems_FarmStockItemId",
                table: "InvoiceLines",
                column: "FarmStockItemId",
                principalTable: "FarmStockItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceLines_FarmStockItems_FarmStockItemId",
                table: "InvoiceLines");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceLines_FarmStockItemId",
                table: "InvoiceLines");

            migrationBuilder.DropColumn(
                name: "FarmStockItemId",
                table: "InvoiceLines");
        }
    }
}
