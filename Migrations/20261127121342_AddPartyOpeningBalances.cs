using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddPartyOpeningBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedPaymentVoucherId",
                table: "Cheques");

            migrationBuilder.DropIndex(
                name: "IX_Cheques_LinkedPaymentVoucherId",
                table: "Cheques");

            migrationBuilder.CreateTable(
                name: "PartyOpeningBalances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    OpeningDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CounterAccountingAccountId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false),
                    ReversalJournalEntryId = table.Column<int>(type: "int", nullable: true),
                    ReversedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartyOpeningBalances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartyOpeningBalances_AccountingAccounts_CounterAccountingAccountId",
                        column: x => x.CounterAccountingAccountId,
                        principalTable: "AccountingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyOpeningBalances_Barns_BarnId",
                        column: x => x.BarnId,
                        principalTable: "Barns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyOpeningBalances_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyOpeningBalances_JournalEntries_ReversalJournalEntryId",
                        column: x => x.ReversalJournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyOpeningBalances_Parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_LinkedPaymentVoucherId",
                table: "Cheques",
                column: "LinkedPaymentVoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyOpeningBalances_BarnId_PartyId_Direction",
                table: "PartyOpeningBalances",
                columns: new[] { "BarnId", "PartyId", "Direction" },
                unique: true,
                filter: "[IsReversed] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PartyOpeningBalances_CounterAccountingAccountId",
                table: "PartyOpeningBalances",
                column: "CounterAccountingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyOpeningBalances_JournalEntryId",
                table: "PartyOpeningBalances",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyOpeningBalances_PartyId",
                table: "PartyOpeningBalances",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyOpeningBalances_ReversalJournalEntryId",
                table: "PartyOpeningBalances",
                column: "ReversalJournalEntryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedPaymentVoucherId",
                table: "Cheques",
                column: "LinkedPaymentVoucherId",
                principalTable: "CashVouchers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cheques_CashVouchers_LinkedPaymentVoucherId",
                table: "Cheques");

            migrationBuilder.DropTable(
                name: "PartyOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_Cheques_LinkedPaymentVoucherId",
                table: "Cheques");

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
    }
}
