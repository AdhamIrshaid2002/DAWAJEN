using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddMoneyTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MoneyTransfers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    TransferDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FromMoneyAccountId = table.Column<int>(type: "int", nullable: false),
                    ToMoneyAccountId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoneyTransfers", x => x.Id);
                    table.CheckConstraint("CK_MoneyTransfers_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_MoneyTransfers_DifferentAccounts", "[FromMoneyAccountId] <> [ToMoneyAccountId]");
                    table.ForeignKey(
                        name: "FK_MoneyTransfers_Barns_BarnId",
                        column: x => x.BarnId,
                        principalTable: "Barns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MoneyTransfers_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MoneyTransfers_MoneyAccounts_FromMoneyAccountId",
                        column: x => x.FromMoneyAccountId,
                        principalTable: "MoneyAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MoneyTransfers_MoneyAccounts_ToMoneyAccountId",
                        column: x => x.ToMoneyAccountId,
                        principalTable: "MoneyAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MoneyTransfers_BarnId_TransferDate",
                table: "MoneyTransfers",
                columns: new[] { "BarnId", "TransferDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MoneyTransfers_FromMoneyAccountId",
                table: "MoneyTransfers",
                column: "FromMoneyAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_MoneyTransfers_IdempotencyKey",
                table: "MoneyTransfers",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoneyTransfers_JournalEntryId",
                table: "MoneyTransfers",
                column: "JournalEntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoneyTransfers_ToMoneyAccountId",
                table: "MoneyTransfers",
                column: "ToMoneyAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MoneyTransfers");
        }
    }
}
