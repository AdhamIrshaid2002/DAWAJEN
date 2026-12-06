using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dawajen.Migrations
{
    /// <inheritdoc />
    public partial class AddFarmStockGrowthAndAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FarmCycleExpenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    ProductionCycleId = table.Column<int>(type: "int", nullable: false),
                    InvoiceLineId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmCycleExpenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FarmCycleExpenses_InvoiceLines_InvoiceLineId",
                        column: x => x.InvoiceLineId,
                        principalTable: "InvoiceLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FarmCycleExpenses_ProductionCycles_ProductionCycleId",
                        column: x => x.ProductionCycleId,
                        principalTable: "ProductionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FarmGrowthRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    ProductionCycleId = table.Column<int>(type: "int", nullable: false),
                    RecordDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AverageWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    FeedUsedKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    SampleSize = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmGrowthRecords", x => x.Id);
                    table.CheckConstraint("CK_FarmGrowth_Feed", "[FeedUsedKg] >= 0");
                    table.CheckConstraint("CK_FarmGrowth_Sample", "[SampleSize] > 0");
                    table.CheckConstraint("CK_FarmGrowth_Weight", "[AverageWeightKg] > 0");
                    table.ForeignKey(
                        name: "FK_FarmGrowthRecords_ProductionCycles_ProductionCycleId",
                        column: x => x.ProductionCycleId,
                        principalTable: "ProductionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FarmStockItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    QuantityOnHand = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    AverageUnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmStockItems", x => x.Id);
                    table.CheckConstraint("CK_FarmStockItem_Cost", "[AverageUnitCost] >= 0");
                    table.CheckConstraint("CK_FarmStockItem_Minimum", "[MinimumQuantity] >= 0");
                    table.CheckConstraint("CK_FarmStockItem_Quantity", "[QuantityOnHand] >= 0");
                    table.ForeignKey(
                        name: "FK_FarmStockItems_Barns_BarnId",
                        column: x => x.BarnId,
                        principalTable: "Barns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FarmStockMovements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarnId = table.Column<int>(type: "int", nullable: false),
                    FarmStockItemId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    MovementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ProductionCycleId = table.Column<int>(type: "int", nullable: true),
                    InvoiceLineId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarmStockMovements", x => x.Id);
                    table.CheckConstraint("CK_FarmStockMovement_Cost", "[UnitCost] >= 0");
                    table.CheckConstraint("CK_FarmStockMovement_Kind", "[Kind] IN ('Receipt','Issue')");
                    table.CheckConstraint("CK_FarmStockMovement_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_FarmStockMovements_FarmStockItems_FarmStockItemId",
                        column: x => x.FarmStockItemId,
                        principalTable: "FarmStockItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FarmStockMovements_InvoiceLines_InvoiceLineId",
                        column: x => x.InvoiceLineId,
                        principalTable: "InvoiceLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FarmCycleExpenses_BarnId_ProductionCycleId",
                table: "FarmCycleExpenses",
                columns: new[] { "BarnId", "ProductionCycleId" });

            migrationBuilder.CreateIndex(
                name: "IX_FarmCycleExpenses_InvoiceLineId",
                table: "FarmCycleExpenses",
                column: "InvoiceLineId",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_FarmCycleExpenses_ProductionCycleId",
                table: "FarmCycleExpenses",
                column: "ProductionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_FarmGrowthRecords_BarnId_ProductionCycleId_RecordDate",
                table: "FarmGrowthRecords",
                columns: new[] { "BarnId", "ProductionCycleId", "RecordDate" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_FarmGrowthRecords_ProductionCycleId",
                table: "FarmGrowthRecords",
                column: "ProductionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_FarmStockItems_BarnId_Code",
                table: "FarmStockItems",
                columns: new[] { "BarnId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_FarmStockMovements_BarnId_MovementDate",
                table: "FarmStockMovements",
                columns: new[] { "BarnId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FarmStockMovements_FarmStockItemId",
                table: "FarmStockMovements",
                column: "FarmStockItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FarmStockMovements_InvoiceLineId",
                table: "FarmStockMovements",
                column: "InvoiceLineId",
                unique: true,
                filter: "[InvoiceLineId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FarmCycleExpenses");

            migrationBuilder.DropTable(
                name: "FarmGrowthRecords");

            migrationBuilder.DropTable(
                name: "FarmStockMovements");

            migrationBuilder.DropTable(
                name: "FarmStockItems");
        }
    }
}
