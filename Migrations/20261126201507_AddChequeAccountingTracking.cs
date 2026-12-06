using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddChequeAccountingTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DepositedAtUtc",
                table: "Cheques",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecognitionJournalEntryId",
                table: "Cheques",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnJournalEntryId",
                table: "Cheques",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SettlementJournalEntryId",
                table: "Cheques",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepositedAtUtc",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "RecognitionJournalEntryId",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "ReturnJournalEntryId",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "SettlementJournalEntryId",
                table: "Cheques");
        }
    }
}
