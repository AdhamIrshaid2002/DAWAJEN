using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddBarnAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BarnAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FarmId = table.Column<int>(type: "int", nullable: false),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BarnAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BarnAssignments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BarnAssignments_Barns_FarmId_BarnId",
                        columns: x => new { x.FarmId, x.BarnId },
                        principalTable: "Barns",
                        principalColumns: new[] { "FarmId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BarnAssignments_FarmMembers_FarmId_UserId",
                        columns: x => new { x.FarmId, x.UserId },
                        principalTable: "FarmMembers",
                        principalColumns: new[] { "FarmId", "UserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BarnAssignments_BarnId",
                table: "BarnAssignments",
                column: "BarnId",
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
                name: "IX_BarnAssignments_UserId",
                table: "BarnAssignments",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarnAssignments");
        }
    }
}
