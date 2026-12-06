using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoicePostingAndChequeLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices");

            migrationBuilder.AddColumn<int>(
                name: "JournalEntryId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PostedAtUtc",
                table: "Invoices",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PostedChequeId",
                table: "InvoiceChequeDrafts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_JournalEntryId",
                table: "Invoices",
                column: "JournalEntryId",
                unique: true,
                filter: "[JournalEntryId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices",
                sql: "[Status] IN ('Draft','Posted')");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChequeDrafts_PostedChequeId",
                table: "InvoiceChequeDrafts",
                column: "PostedChequeId",
                unique: true,
                filter: "[PostedChequeId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceChequeDrafts_Cheques_PostedChequeId",
                table: "InvoiceChequeDrafts",
                column: "PostedChequeId",
                principalTable: "Cheques",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_JournalEntries_JournalEntryId",
                table: "Invoices",
                column: "JournalEntryId",
                principalTable: "JournalEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceChequeDrafts_Cheques_PostedChequeId",
                table: "InvoiceChequeDrafts");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_JournalEntries_JournalEntryId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_JournalEntryId",
                table: "Invoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceChequeDrafts_PostedChequeId",
                table: "InvoiceChequeDrafts");

            migrationBuilder.DropColumn(
                name: "JournalEntryId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "PostedAtUtc",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "PostedChequeId",
                table: "InvoiceChequeDrafts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Invoices_Status",
                table: "Invoices",
                sql: "[Status] = 'Draft'");
        }
    }
}
