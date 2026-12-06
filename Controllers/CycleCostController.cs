using System;
using System.Collections.Generic;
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

// Read-only operational report. Does NOT create journal entries, inventory movements, or invoices.
[Authorize(Roles = "Employee")]
public sealed class CycleCostController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CycleCostController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? cycleId)
    {
        var uid = _users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(uid)) return Forbid();
        int? barnId = await _db.BarnAssignments.AsNoTracking()
            .Where(a => a.UserId == uid && a.Barn.IsActive)
            .Select(a => (int?)a.BarnId).SingleOrDefaultAsync();
        if (!barnId.HasValue) return Forbid();
        int barn = barnId.Value;

        var cycles = await _db.ProductionCycles.AsNoTracking()
            .Where(c => c.BarnId == barn).OrderByDescending(c => c.Id)
            .Select(c => new { c.Id, c.CycleName, c.Status, c.InitialChickCount })
            .ToListAsync();
        var vm = new CycleCostViewModel {
            Cycles = cycles.Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.CycleName }).ToList()
        };
        if (cycles.Count == 0) return View(vm);
        int selected = cycleId ?? cycles[0].Id;
        var cycle = cycles.FirstOrDefault(c => c.Id == selected);
        if (cycle == null) return NotFound();
        vm.CycleId = selected;
        vm.CycleName = cycle.CycleName;
        vm.CycleStatus = cycle.Status;
        vm.InitialChicks = cycle.InitialChickCount;

        vm.Mortality = await _db.DailyMortalities.AsNoTracking()
            .Where(m => m.ProductionCycleId == selected && m.ProductionCycle.BarnId == barn)
            .SumAsync(m => (int?)m.DeadCount) ?? 0;

        var birdSaleLines = await _db.InvoiceLines.AsNoTracking()
            .Where(l => l.Invoice.BarnId == barn && l.Invoice.ProductionCycleId == selected
                && l.Invoice.Type == "Sale" && l.Invoice.Status == "Posted"
                && !l.Invoice.IsDeleted && l.IsLiveBirdSale)
            .Select(l => new { l.Quantity, l.UnitPrice }).ToListAsync();
        vm.SoldBirds = birdSaleLines.Sum(x => x.Quantity);
        vm.LiveBirdSalesRevenue = birdSaleLines.Sum(x => x.Quantity * x.UnitPrice);

        var otherSales = await _db.InvoiceLines.AsNoTracking()
            .Where(l => l.Invoice.BarnId == barn && l.Invoice.ProductionCycleId == selected
                && l.Invoice.Type == "Sale" && l.Invoice.Status == "Posted"
                && !l.Invoice.IsDeleted && !l.IsLiveBirdSale)
            .Select(l => new { l.Quantity, l.UnitPrice }).ToListAsync();
        vm.OtherSalesRevenue = otherSales.Sum(x => x.Quantity * x.UnitPrice);

        // Match inventory issues to selected cycle. Exclude stock sold through a sale invoice:
        // those are COGS/other goods, not chicken-rearing consumption.
        var issues = await _db.FarmStockMovements.AsNoTracking()
            .Where(m => m.BarnId == barn && m.ProductionCycleId == selected && m.Kind == "Issue")
            .Select(m => new {
                m.Id, m.Quantity, m.UnitCost,
                Category = m.FarmStockItem.Category,
                SaleInvoiceLine = m.InvoiceLineId.HasValue && m.InvoiceLine != null
                    && m.InvoiceLine.Invoice.Type == "Sale"
            }).ToListAsync();
        var consumption = issues.Where(x => !x.SaleInvoiceLine).ToList();
        vm.StockIssueCount = consumption.Count;
        vm.ExcludedSaleStockIssues = issues.Count - consumption.Count;
        vm.StockConsumptionCost = consumption.Sum(x => x.Quantity * x.UnitCost);
        foreach (var g in consumption.GroupBy(x => x.Category))
            vm.CostRows.Add(new CycleCostRow {
                Name = g.Key switch {
                    "Feed" => "أعلاف مصروفة", "Medicine" => "أدوية مصروفة",
                    "Chicks" => "صيصان مصروفة", "Supplies" => "مستلزمات مصروفة",
                    _ => "مواد أخرى مصروفة"
                }, Source = "صرف مخزون", Amount = g.Sum(x => x.Quantity * x.UnitCost)
            });

        // A purchase line may be connected to the cycle in either of two ways:
        // invoice.ProductionCycleId or an explicit FarmCycleExpense allocation.
        // Deduplicate by InvoiceLine.Id. Stock-linked purchases are intentionally NOT
        // counted here, because they only become a production cost when issued.
        var allocatedIds = await _db.FarmCycleExpenses.AsNoTracking()
            .Where(e => e.BarnId == barn && e.ProductionCycleId == selected && !e.IsDeleted
                && e.InvoiceLine.Invoice.BarnId == barn
                && e.InvoiceLine.Invoice.Type == "Purchase"
                && e.InvoiceLine.Invoice.Status == "Posted" && !e.InvoiceLine.Invoice.IsDeleted)
            .Select(e => e.InvoiceLineId).Distinct().ToListAsync();

        var directLines = await _db.InvoiceLines.AsNoTracking()
            .Where(l => l.Invoice.BarnId == barn && l.Invoice.Type == "Purchase"
                && l.Invoice.Status == "Posted" && !l.Invoice.IsDeleted
                && (l.Invoice.ProductionCycleId == selected || allocatedIds.Contains(l.Id)))
            .Select(l => new {
                l.Id, l.Description, l.Quantity, l.UnitPrice, l.FarmStockItemId,
                l.Invoice.ProductionCycleId
            }).ToListAsync();
        var directCosts = directLines.Where(x => !x.FarmStockItemId.HasValue).ToList();
        vm.NonStockLineCount = directCosts.Count;
        vm.MissingAllocationCount = directCosts.Count(x => !allocatedIds.Contains(x.Id));
        vm.DirectNonStockCost = directCosts.Sum(x => x.Quantity * x.UnitPrice);
        foreach (var g in directCosts.GroupBy(x => x.Description.Trim(), StringComparer.OrdinalIgnoreCase))
            vm.CostRows.Add(new CycleCostRow {
                Name = g.Key, Source = "فاتورة مشتريات غير مخزنية",
                Amount = g.Sum(x => x.Quantity * x.UnitPrice)
            });

        // The most recent sampled flock weight is NOT the verified sold-weight in kg.
        vm.AvgWeightKg = await _db.FarmGrowthRecords.AsNoTracking()
            .Where(g => g.BarnId == barn && g.ProductionCycleId == selected
                && !g.IsDeleted && g.AverageWeightKg > 0)
            .OrderByDescending(g => g.RecordDate).ThenByDescending(g => g.Id)
            .Select(g => (decimal?)g.AverageWeightKg).FirstOrDefaultAsync();

        if (vm.SoldBirds == 0) vm.Warnings.Add("لا توجد مبيعات دجاج حية معتمدة وموسومة داخل الدورة؛ تكلفة الطير المباع غير متاحة.");
        if (!vm.AvgWeightKg.HasValue) vm.Warnings.Add("لا يوجد متوسط وزن مسجل؛ لا يمكن عرض تقدير الكيلوغرام.");
        if (cycle.Status == "Active") vm.Warnings.Add("الدورة ما زالت نشطة؛ التكاليف والمبيعات قد تكون غير مكتملة.");
        if (vm.ExcludedSaleStockIssues > 0) vm.Warnings.Add("استُبعد صرف مخزون مرتبط بفواتير بيع من تكلفة التربية؛ راجع تكلفته كبضاعة مباعة منفصلة.");
        if (vm.BirdsAvailable < 0) vm.Warnings.Add("عدد الطيور المحسوب سالب: راجع النفوق وفواتير بيع الدجاج.");
        vm.Warnings.Add("هذا هامش تشغيلي تقديري وليس صافي ربح معتمداً: لا يشمل تكاليف أو تعديلات لم تُربط بالدورة، ولا يسوّي جرد آخر المدة أو الضرائب أو الإهلاك.");
        vm.Warnings.Add("تكلفة الكيلو تعتمد على آخر متوسط وزن مضروباً بعدد الطيور المباعة، وليس الوزن الفعلي في فواتير البيع.");
        vm.CostRows = vm.CostRows.OrderByDescending(x => x.Amount).ThenBy(x => x.Name).ToList();
        return View(vm);
    }
}
