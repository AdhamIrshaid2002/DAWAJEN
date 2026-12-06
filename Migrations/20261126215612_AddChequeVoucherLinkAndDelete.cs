using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddChequeVoucherLinkAndDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "Cheques",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedByUserId",
                table: "Cheques",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Cheques",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "LinkedCashVoucherId",
                table: "Cheques",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_LinkedCashVoucherId",
                table: "Cheques",
                column: "LinkedCashVoucherId",
                unique: true,
                filter: "[LinkedCashVoucherId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedCashVoucherId",
                table: "Cheques",
                column: "LinkedCashVoucherId",
                principalTable: "CashVouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedCashVoucherId",
                table: "Cheques");

            migrationBuilder.DropIndex(
                name: "IX_Cheques_LinkedCashVoucherId",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "LinkedCashVoucherId",
                table: "Cheques");
        }
    }
}
