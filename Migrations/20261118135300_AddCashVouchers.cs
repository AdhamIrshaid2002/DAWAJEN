using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddCashVouchers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashVouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    VoucherNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    VoucherDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MoneyAccountId = table.Column<int>(type: "int", nullable: false),
                    CounterAccountingAccountId = table.Column<int>(type: "int", nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExternalReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false),
                    ReversalJournalEntryId = table.Column<int>(type: "int", nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReversedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashVouchers", x => x.Id);
                    table.CheckConstraint("CK_CashVouchers_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_CashVouchers_Reversal", "([Status] = 'Posted' AND [ReversalJournalEntryId] IS NULL) OR ([Status] = 'Reversed' AND [ReversalJournalEntryId] IS NOT NULL)");
                    table.CheckConstraint("CK_CashVouchers_Status", "[Status] IN ('Posted','Reversed')");
                    table.CheckConstraint("CK_CashVouchers_Type", "[Type] IN ('Receipt','Payment')");
                    table.ForeignKey(
                        name: "FK_CashVouchers_AccountingAccounts_CounterAccountingAccountId",
                        column: x => x.CounterAccountingAccountId,
                        principalTable: "AccountingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashVouchers_Barns_BarnId",
                        column: x => x.BarnId,
                        principalTable: "Barns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashVouchers_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashVouchers_JournalEntries_ReversalJournalEntryId",
                        column: x => x.ReversalJournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashVouchers_MoneyAccounts_MoneyAccountId",
                        column: x => x.MoneyAccountId,
                        principalTable: "MoneyAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashVouchers_Parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_BarnId_VoucherDate",
                table: "CashVouchers",
                columns: new[] { "BarnId", "VoucherDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_BarnId_VoucherNumber",
                table: "CashVouchers",
                columns: new[] { "BarnId", "VoucherNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_CounterAccountingAccountId",
                table: "CashVouchers",
                column: "CounterAccountingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_IdempotencyKey",
                table: "CashVouchers",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_JournalEntryId",
                table: "CashVouchers",
                column: "JournalEntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_MoneyAccountId",
                table: "CashVouchers",
                column: "MoneyAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_PartyId",
                table: "CashVouchers",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashVouchers_ReversalJournalEntryId",
                table: "CashVouchers",
                column: "ReversalJournalEntryId",
                unique: true,
                filter: "[ReversalJournalEntryId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CashVouchers");
        }
    }
}
