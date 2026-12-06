using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class MakeBarnsIndependent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BarnAssignments_Barns_FarmId_BarnId",
                table: "BarnAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_BarnAssignments_FarmMembers_FarmId_UserId",
                table: "BarnAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Barns_Farms_FarmId",
                table: "Barns");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCycles_Barns_FarmId_BarnId",
                table: "ProductionCycles");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCycles_Farms_FarmId",
                table: "ProductionCycles");

            migrationBuilder.DropTable(
                name: "FarmMembers");

            migrationBuilder.DropTable(
                name: "Farms");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCycles_FarmId_BarnId",
                table: "ProductionCycles");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Barns_FarmId_Id",
                table: "Barns");

            migrationBuilder.DropIndex(
                name: "IX_Barns_FarmId_Name",
                table: "Barns");

            migrationBuilder.DropIndex(
                name: "IX_BarnAssignments_FarmId_BarnId",
                table: "BarnAssignments");

            migrationBuilder.DropIndex(
                name: "IX_BarnAssignments_FarmId_UserId",
                table: "BarnAssignments");

            migrationBuilder.DropColumn(
                name: "FarmId",
                table: "ProductionCycles");

            migrationBuilder.DropColumn(
                name: "FarmId",
                table: "Barns");

            migrationBuilder.DropColumn(
                name: "FarmId",
                table: "BarnAssignments");

            migrationBuilder.CreateIndex(
                name: "IX_Barns_Name",
                table: "Barns",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BarnAssignments_Barns_BarnId",
                table: "BarnAssignments",
                column: "BarnId",
                principalTable: "Barns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCycles_Barns_BarnId",
                table: "ProductionCycles",
                column: "BarnId",
                principalTable: "Barns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BarnAssignments_Barns_BarnId",
                table: "BarnAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCycles_Barns_BarnId",
                table: "ProductionCycles");

            migrationBuilder.DropIndex(
                name: "IX_Barns_Name",
                table: "Barns");

            migrationBuilder.AddColumn<int>(
                name: "FarmId",
                table: "ProductionCycles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FarmId",
                table: "Barns",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FarmId",
                table: "BarnAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Barns_FarmId_Id",
                table: "Barns",
                columns: new[] { "FarmId", "Id" });

            migrationBuilder.CreateTable(
                name: "Farms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Farms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FarmMembers",
                columns: table => new
                {
                    FarmId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmMembers", x => new { x.FarmId, x.UserId });
                    table.ForeignKey(
                        name: "FK_FarmMembers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FarmMembers_Farms_FarmId",
                        column: x => x.FarmId,
                        principalTable: "Farms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCycles_FarmId_BarnId",
                table: "ProductionCycles",
                columns: new[] { "FarmId", "BarnId" });

            migrationBuilder.CreateIndex(
                name: "IX_Barns_FarmId_Name",
                table: "Barns",
                columns: new[] { "FarmId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BarnAssignments_FarmId_BarnId",
                table: "BarnAssignments",
                columns: new[] { "FarmId", "BarnId" });

            migrationBuilder.CreateIndex(
                name: "IX_BarnAssignments_FarmId_UserId",
                table: "BarnAssignments",
                columns: new[] { "FarmId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_FarmMembers_UserId",
                table: "FarmMembers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_BarnAssignments_Barns_FarmId_BarnId",
                table: "BarnAssignments",
                columns: new[] { "FarmId", "BarnId" },
                principalTable: "Barns",
                principalColumns: new[] { "FarmId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BarnAssignments_FarmMembers_FarmId_UserId",
                table: "BarnAssignments",
                columns: new[] { "FarmId", "UserId" },
                principalTable: "FarmMembers",
                principalColumns: new[] { "FarmId", "UserId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Barns_Farms_FarmId",
                table: "Barns",
                column: "FarmId",
                principalTable: "Farms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCycles_Barns_FarmId_BarnId",
                table: "ProductionCycles",
                columns: new[] { "FarmId", "BarnId" },
                principalTable: "Barns",
                principalColumns: new[] { "FarmId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCycles_Farms_FarmId",
                table: "ProductionCycles",
                column: "FarmId",
                principalTable: "Farms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
