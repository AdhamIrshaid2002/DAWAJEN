using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddChequeIssuedPaymentLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LinkedPaymentVoucherId",
                table: "Cheques",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_LinkedPaymentVoucherId",
                table: "Cheques",
                column: "LinkedPaymentVoucherId",
                unique: true,
                filter: "[LinkedPaymentVoucherId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedPaymentVoucherId",
                table: "Cheques",
                column: "LinkedPaymentVoucherId",
                principalTable: "CashVouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedPaymentVoucherId",
                table: "Cheques");

            migrationBuilder.DropIndex(
                name: "IX_Cheques_LinkedPaymentVoucherId",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "LinkedPaymentVoucherId",
                table: "Cheques");
        }
    }
}
