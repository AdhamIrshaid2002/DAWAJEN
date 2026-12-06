using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.Services;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public class DailyConsumptionController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DailyConsumptionController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    private async Task<int?> BarnIdAsync()
    {
        var userId = _users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return null;
        return await _db.BarnAssignments.AsNoTracking()
            .Where(a => a.UserId == userId && a.Barn.IsActive)
            .Select(a => (int?)a.BarnId).SingleOrDefaultAsync();
    }

    private async Task LoadOptionsAsync(DailyConsumptionViewModel vm, int barnId)
    {
        vm.StockItems = await _db.FarmStockItems.AsNoTracking()
            .Where(i => i.BarnId == barnId && i.IsActive && !i.IsDeleted)
            .OrderBy(i => i.Category).ThenBy(i => i.Name)
            .Select(i => new SelectListItem
            {
                Value = i.Id.ToString(),
                Text = i.Name + " — " + i.Unit + " (المتوفر: " + i.QuantityOnHand + ")"
            }).ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Create(int cycleId)
    {
        int? barnId = await BarnIdAsync();
        if (barnId is null) return Forbid();
        var cycle = await _db.ProductionCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == cycleId && c.BarnId == barnId && c.Status == "Active");
        if (cycle == null) return NotFound();

        var vm = new DailyConsumptionViewModel
        {
            CycleId = cycle.Id,
            CycleName = cycle.CycleName,
            CycleStartDate = cycle.StartDate
        };
        await LoadOptionsAsync(vm, barnId.Value);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DailyConsumptionViewModel vm)
    {
        int? barnId = await BarnIdAsync();
        var userId = _users.GetUserId(User);
        if (barnId is null || string.IsNullOrEmpty(userId)) return Forbid();

        var cycle = await _db.ProductionCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == vm.CycleId && c.BarnId == barnId && c.Status == "Active");
        if (cycle == null) return NotFound();
        vm.CycleName = cycle.CycleName;
        vm.CycleStartDate = cycle.StartDate;

        DateOnly date = default;
        try { date = new DateOnly(vm.Year, vm.Month, vm.Day); }
        catch (ArgumentOutOfRangeException) { ModelState.AddModelError("", "تاريخ التسجيل غير صالح."); }

        if (date != default && (date < cycle.StartDate || date > DateOnly.FromDateTime(DateTime.Today)))
            ModelState.AddModelError("", "التاريخ يجب أن يكون من بداية الدورة حتى اليوم.");

        vm.Lines ??= new();
        if (vm.Lines.Count < 1 || vm.Lines.Count > 30)
            ModelState.AddModelError("", "أدخل من صنف واحد إلى 30 صنفاً.");

        foreach (var line in vm.Lines)
        {
            if (line.StockItemId <= 0 || line.Quantity <= 0 ||
                decimal.Round(line.Quantity, 3) != line.Quantity)
                ModelState.AddModelError("", "تأكد من الصنف والكمية (حتى 3 منازل عشرية).");
        }

        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(vm, barnId.Value);
            return View(vm);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            await FinancialLockService.LockBarnAsync(_db, barnId.Value);
            var requested = vm.Lines.GroupBy(l => l.StockItemId)
                .Select(g => new { ItemId = g.Key, Quantity = g.Sum(l => l.Quantity) })
                .ToList();

            // Recheck status after taking the lock.
            if (!await _db.ProductionCycles.AsNoTracking()
                .AnyAsync(c => c.Id == vm.CycleId && c.BarnId == barnId && c.Status == "Active"))
                throw new InvalidOperationException("الدورة لم تعد نشطة.");

            var ids = requested.Select(x => x.ItemId).ToList();
            var items = await _db.FarmStockItems
                .Where(i => i.BarnId == barnId && ids.Contains(i.Id) && i.IsActive && !i.IsDeleted)
                .ToDictionaryAsync(i => i.Id);
            if (items.Count != requested.Count)
                throw new InvalidOperationException("هناك صنف غير موجود أو موقوف في هذا البركس.");

            foreach (var r in requested)
                if (r.Quantity > items[r.ItemId].QuantityOnHand)
                    throw new InvalidOperationException("الرصيد لا يكفي للصنف: " + items[r.ItemId].Name);

            foreach (var r in requested)
            {
                var item = items[r.ItemId];
                var cost = item.AverageUnitCost;
                item.QuantityOnHand -= r.Quantity;
                if (item.QuantityOnHand == 0) item.AverageUnitCost = 0;
                _db.FarmStockMovements.Add(new FarmStockMovement
                {
                    BarnId = barnId.Value,
                    FarmStockItemId = item.Id,
                    Kind = "Issue",
                    MovementDate = date,
                    Quantity = r.Quantity,
                    UnitCost = cost,
                    ProductionCycleId = vm.CycleId,
                    Description = "استهلاك يومي — " + (string.IsNullOrWhiteSpace(vm.Notes) ? item.Name : vm.Notes.Trim()),
                    CreatedByUserId = userId
                });
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Success"] = "تم تسجيل الاستهلاك وخصمه من المخزون وربطه بالدورة.";
            return RedirectToAction(nameof(History), new { cycleId = vm.CycleId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "تعذر تسجيل الاستهلاك؛ راجع رصيد المخزون وحاول مرة أخرى.");
        }
        await LoadOptionsAsync(vm, barnId.Value);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> History(int cycleId)
    {
        int? barnId = await BarnIdAsync();
        if (barnId == null) return Forbid();
        var cycle = await _db.ProductionCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == cycleId && c.BarnId == barnId);
        if (cycle == null) return NotFound();
        ViewBag.CycleId = cycleId;
        ViewBag.CycleName = cycle.CycleName;
        ViewBag.IsActive = cycle.Status == "Active";
        var history = await _db.FarmStockMovements.AsNoTracking()
            .Include(m => m.FarmStockItem)
            .Where(m => m.BarnId == barnId && m.ProductionCycleId == cycleId && m.Kind == "Issue")
            .OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.Id)
            .Take(500).ToListAsync();
        return View(history);
    }
}
