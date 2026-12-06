using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class IntegrateInvoiceCashBankAndCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices");

            migrationBuilder.AddColumn<int>(
                name: "BankMoneyAccountId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BankVoucherId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "Invoices",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "Invoices",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CashMoneyAccountId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CashVoucherId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReversalJournalEntryId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_BankMoneyAccountId",
                table: "Invoices",
                column: "BankMoneyAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_BankVoucherId",
                table: "Invoices",
                column: "BankVoucherId",
                unique: true,
                filter: "[BankVoucherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CashMoneyAccountId",
                table: "Invoices",
                column: "CashMoneyAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CashVoucherId",
                table: "Invoices",
                column: "CashVoucherId",
                unique: true,
                filter: "[CashVoucherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_ReversalJournalEntryId",
                table: "Invoices",
                column: "ReversalJournalEntryId",
                unique: true,
                filter: "[ReversalJournalEntryId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices",
                sql: "[Status] IN ('Draft','Posted','Cancelled')");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_CashVouchers_BankVoucherId",
                table: "Invoices",
                column: "BankVoucherId",
                principalTable: "CashVouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_CashVouchers_CashVoucherId",
                table: "Invoices",
                column: "CashVoucherId",
                principalTable: "CashVouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_JournalEntries_ReversalJournalEntryId",
                table: "Invoices",
                column: "ReversalJournalEntryId",
                principalTable: "JournalEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_MoneyAccounts_BankMoneyAccountId",
                table: "Invoices",
                column: "BankMoneyAccountId",
                principalTable: "MoneyAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_MoneyAccounts_CashMoneyAccountId",
                table: "Invoices",
                column: "CashMoneyAccountId",
                principalTable: "MoneyAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_CashVouchers_BankVoucherId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_CashVouchers_CashVoucherId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_JournalEntries_ReversalJournalEntryId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_MoneyAccounts_BankMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_MoneyAccounts_CashMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_BankMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_BankVoucherId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CashMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CashVoucherId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_ReversalJournalEntryId",
                table: "Invoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "BankMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "BankVoucherId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CashMoneyAccountId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CashVoucherId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "ReversalJournalEntryId",
                table: "Invoices");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices",
                sql: "[Status] IN ('Draft','Posted')");
        }
    }
}
