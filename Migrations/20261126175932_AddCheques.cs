using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddCheques : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cheques",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ChequeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    MoneyAccountId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SettledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cheques", x => x.Id);
                    table.CheckConstraint("CK_Cheques_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Cheques_Direction", "[Direction] IN ('Received','Issued')");
                    table.CheckConstraint("CK_Cheques_Status", "[Status] IN ('Pending','Deposited','Cleared','Returned','Cancelled')");
                    table.ForeignKey(
                        name: "FK_Cheques_Barns_BarnId",
                        column: x => x.BarnId,
                        principalTable: "Barns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheques_MoneyAccounts_MoneyAccountId",
                        column: x => x.MoneyAccountId,
                        principalTable: "MoneyAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheques_Parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_BarnId_ChequeNumber",
                table: "Cheques",
                columns: new[] { "BarnId", "ChequeNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_BarnId_Direction_Status",
                table: "Cheques",
                columns: new[] { "BarnId", "Direction", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_BarnId_DueDate",
                table: "Cheques",
                columns: new[] { "BarnId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_MoneyAccountId",
                table: "Cheques",
                column: "MoneyAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheques_PartyId",
                table: "Cheques",
                column: "PartyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cheques");
        }
    }
}
