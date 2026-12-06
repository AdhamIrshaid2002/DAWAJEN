using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddChequeReturnTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReturnReason",
                table: "Cheques",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAtUtc",
                table: "Cheques",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnReason",
                table: "Cheques");

            migrationBuilder.DropColumn(
                name: "ReturnedAtUtc",
                table: "Cheques");
        }
    }
}
