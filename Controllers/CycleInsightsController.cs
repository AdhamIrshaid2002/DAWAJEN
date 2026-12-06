using System;
using System.Linq;
using System.Threading.Tasks;
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public sealed class CycleInsightsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CycleInsightsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? cycleId)
    {
        string? userId = _users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        int? barnId = await _db.BarnAssignments.AsNoTracking()
            .Where(x => x.UserId == userId && x.Barn.IsActive)
            .Select(x => (int?)x.BarnId).SingleOrDefaultAsync();
        if (!barnId.HasValue) return Forbid();

        var availableCycles = await _db.ProductionCycles.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.CycleName, x.Status, x.InitialChickCount })
            .ToListAsync();

        var model = new CycleInsightsViewModel
        {
            Cycles = availableCycles.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(), Text = x.CycleName
            }).ToList()
        };

        if (!availableCycles.Any()) return View(model);
        int selectedId = cycleId ?? availableCycles[0].Id;
        var cycle = availableCycles.FirstOrDefault(x => x.Id == selectedId);
        if (cycle == null) return NotFound();

        model.CycleId = selectedId;
        model.CycleName = cycle.CycleName;
        model.CycleStatus = cycle.Status;
        model.InitialChicks = cycle.InitialChickCount;

        // All queries are scoped to BOTH the selected barn and production cycle.
        var invoices = await _db.Invoices.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value && x.ProductionCycleId == selectedId
                        && x.Status == "Posted" && !x.IsDeleted)
            .Select(x => new CycleInvoiceRow
            {
                Id = x.Id,
                Number = x.InvoiceNumber,
                Type = x.Type,
                Date = x.InvoiceDate,
                Party = x.Party.Name,
                Total = x.Lines.Sum(l => l.Quantity * l.UnitPrice)
            })
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
            .ToListAsync();
        model.Invoices = invoices;
        model.SalesTotal = invoices.Where(x => x.Type == "Sale").Sum(x => x.Total);
        model.PurchasesTotal = invoices.Where(x => x.Type == "Purchase").Sum(x => x.Total);
        model.SaleInvoices = invoices.Count(x => x.Type == "Sale");
        model.PurchaseInvoices = invoices.Count(x => x.Type == "Purchase");

        var saleLines = await _db.InvoiceLines.AsNoTracking()
            .Where(x => x.Invoice.BarnId == barnId.Value && x.Invoice.ProductionCycleId == selectedId
                && x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted && x.Invoice.Type == "Sale")
            .Select(x => new { x.Description, x.Unit, x.Quantity, x.UnitPrice })
            .ToListAsync();
        // Break down purchases by stock-linked vs service/free line; read-only, no postings.
        var purchaseLines = await _db.InvoiceLines.AsNoTracking()
            .Where(x => x.Invoice.BarnId == barnId.Value
                && x.Invoice.ProductionCycleId == selectedId
                && x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted
                && x.Invoice.Type == "Purchase")
            .Select(x => new { x.FarmStockItemId, x.Quantity, x.UnitPrice })
            .ToListAsync();
        model.InventoryPurchaseLines = purchaseLines.Where(x => x.FarmStockItemId.HasValue)
            .Sum(x => x.Quantity * x.UnitPrice);
        model.NonInventoryPurchaseLines = purchaseLines.Where(x => !x.FarmStockItemId.HasValue)
            .Sum(x => x.Quantity * x.UnitPrice);

        // These are only labels for already-posted purchase lines, not new expenses.
        // Can include purchase lines that lack an Invoice.ProductionCycleId because
        // the allocation is explicitly linked to this cycle.
        var expenseLines = await _db.FarmCycleExpenses.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value && x.ProductionCycleId == selectedId
                && !x.IsDeleted && x.InvoiceLine.Invoice.BarnId == barnId.Value
                && x.InvoiceLine.Invoice.Type == "Purchase"
                && x.InvoiceLine.Invoice.Status == "Posted"
                && !x.InvoiceLine.Invoice.IsDeleted)
            .Select(x => new {
                x.Category, x.InvoiceLineId,
                x.InvoiceLine.Quantity, x.InvoiceLine.UnitPrice
            }).ToListAsync();
        model.ExpenseCategories = expenseLines.GroupBy(x => x.Category)
            .Select(g => new CycleExpenseCategoryRow {
                Category = g.Key,
                Count = g.Select(x => x.InvoiceLineId).Distinct().Count(),
                Amount = g.GroupBy(x => x.InvoiceLineId)
                    .Sum(h => h.First().Quantity * h.First().UnitPrice)
            })
            .OrderByDescending(x => x.Amount).ToList();
        model.CategorizedPurchases = model.ExpenseCategories.Sum(x => x.Amount);

        model.SaleItems = saleLines.GroupBy(x => new { x.Description, x.Unit })
            .Select(g => new CycleItemRow
            {
                Description = g.Key.Description,
                Unit = g.Key.Unit,
                Quantity = g.Sum(x => x.Quantity),
                Value = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(x => x.Value).ToList();

        model.StockMoves = await _db.FarmStockMovements.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value && x.ProductionCycleId == selectedId)
            .OrderByDescending(x => x.MovementDate).ThenByDescending(x => x.Id)
            .Select(x => new CycleStockRow
            {
                Date = x.MovementDate,
                Name = x.FarmStockItem.Name,
                Unit = x.FarmStockItem.Unit,
                Kind = x.Kind,
                Quantity = x.Quantity,
                Value = x.Quantity * x.UnitCost,
                InvoiceLineId = x.InvoiceLineId
            }).ToListAsync();
        model.StockReceiptValue = model.StockMoves.Where(x => x.Kind == "Receipt").Sum(x => x.Value);
        model.StockIssueCost = model.StockMoves.Where(x => x.Kind == "Issue").Sum(x => x.Value);

        model.Growth = await _db.FarmGrowthRecords.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value && x.ProductionCycleId == selectedId && !x.IsDeleted)
            .OrderBy(x => x.RecordDate)
            .Select(x => new CycleGrowthRow
            {
                Date = x.RecordDate,
                AverageWeightKg = x.AverageWeightKg,
                FeedUsedKg = x.FeedUsedKg,
                SampleSize = x.SampleSize
            }).ToListAsync();

        model.Mortality = await _db.DailyMortalities.AsNoTracking()
            .Where(x => x.ProductionCycleId == selectedId && x.ProductionCycle.BarnId == barnId.Value)
            .OrderBy(x => x.RecordDate)
            .Select(x => new CycleMortalityRow
            {
                Date = x.RecordDate,
                Count = x.DeadCount
            }).ToListAsync();
        model.TotalMortality = model.Mortality.Sum(x => x.Count);

        // Sale quantity is counted ONLY from explicit live-bird invoice lines.
        // Drafts, cancelled invoices and regular stock items are excluded.
        model.SoldBirds = (int)(await _db.InvoiceLines.AsNoTracking()
            .Where(x => x.IsLiveBirdSale && x.Invoice.BarnId == barnId.Value &&
                x.Invoice.ProductionCycleId == selectedId && x.Invoice.Type == "Sale" &&
                x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted)
            .SumAsync(x => (decimal?)x.Quantity) ?? 0m);

        return View(model);
    }
}
