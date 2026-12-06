
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public class ProductionCyclesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ProductionCyclesController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    // تحديد البركس من حساب الزبون
    private async Task<Barn?> GetCurrentBarnAsync()
    {
        var userId = _users.GetUserId(User);

        if (string.IsNullOrEmpty(userId))
            return null;

        return await _db.BarnAssignments
            .AsNoTracking()
            .Where(a => a.UserId == userId &&
                        a.Barn.IsActive)
            .Select(a => a.Barn)
            .FirstOrDefaultAsync();
    }

    // عرض دورات البركس
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        var cycles = await _db.ProductionCycles
            .AsNoTracking()
            .Where(c => c.BarnId == barn.Id)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync();

        ViewBag.BarnName = barn.Name;

        return View(cycles);
    }

    // فتح صفحة إضافة دورة جديدة
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        ViewBag.BarnName = barn.Name;

        return View(new ProductionCycleCreateViewModel());
    }

    // حفظ دورة جديدة
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ProductionCycleCreateViewModel model)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        ViewBag.BarnName = barn.Name;

        if (!ModelState.IsValid)
            return View(model);

        if (string.IsNullOrWhiteSpace(model.CycleName))
        {
            ModelState.AddModelError(
                nameof(model.CycleName),
                "اسم الدورة مطلوب");

            return View(model);
        }

      

        if (await _db.ProductionCycles.AnyAsync(c =>
                c.BarnId == barn.Id &&
                c.Status == "Active"))
        {
            ModelState.AddModelError(
                string.Empty,
                "يوجد دورة نشطة بالفعل لهذا البركس");

            return View(model);
        }

        var cycle = new ProductionCycle
        {
            BarnId = barn.Id,
            CycleName = model.CycleName.Trim(),
            StartDate = model.StartDate,
            InitialChickCount = model.InitialChickCount,
            ChickPurchasePrice = model.ChickPurchasePrice,
            Breed = model.Breed?.Trim(),
            Status = "Active"
        };

        _db.ProductionCycles.Add(cycle);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "تعذر إنشاء الدورة. تحقق من البيانات ومن عدم وجود دورة نشطة أخرى.");

            return View(model);
        }

        TempData["Success"] =
            "تم إنشاء دورة التربية بنجاح";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var barn = await GetCurrentBarnAsync();
        if (barn == null)
            return Forbid();

        var cycle = await _db.ProductionCycles
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.Id == id && c.BarnId == barn.Id);

        if (cycle == null)
            return NotFound();

        var records = await _db.DailyMortalities
            .AsNoTracking()
            .Where(d => d.ProductionCycleId == cycle.Id)
            .OrderByDescending(d => d.RecordDate)
            .ToListAsync();

        var totalDead = records.Sum(d => d.DeadCount);

        var model = new CycleDetailsViewModel
        {
            Cycle = cycle,
            Records = records,
            TotalDead = totalDead,
            Remaining = cycle.InitialChickCount - totalDead,
            MortalityPercentage = cycle.InitialChickCount > 0
                ? Math.Round(
                    100m * totalDead / cycle.InitialChickCount, 2)
                : 0
        };

        ViewBag.BarnName = barn.Name;
        return View(model);
    }

    // تسجيل النافق اليومي
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMortality(
        int cycleId,
        DailyMortalityCreateViewModel model)
    {
        var barn = await GetCurrentBarnAsync();
        if (barn == null)
            return Forbid();

        var cycle = await _db.ProductionCycles
            .FirstOrDefaultAsync(c =>
                c.Id == cycleId && c.BarnId == barn.Id);

        if (cycle == null)
            return NotFound();

        if (cycle.Status != "Active")
        {
            TempData["Error"] = "لا يمكن تعديل دورة منتهية";
            return RedirectToAction(nameof(Details),
                new { id = cycleId });
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (!ModelState.IsValid ||
            model.RecordDate < cycle.StartDate ||
            model.RecordDate > today)
        {
            TempData["Error"] = "تحقق من التاريخ وعدد النافق";
            return RedirectToAction(nameof(Details),
                new { id = cycleId });
        }

        // حماية الحساب عند وصول طلبين في نفس الوقت
        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        try
        {
            var alreadyRecorded = await _db.DailyMortalities
                .AnyAsync(d =>
                    d.ProductionCycleId == cycleId &&
                    d.RecordDate == model.RecordDate);

            if (alreadyRecorded)
            {
                TempData["Error"] =
                    "تم تسجيل النافق لهذا اليوم مسبقاً";

                return RedirectToAction(nameof(Details),
                    new { id = cycleId });
            }

            var totalDead = await _db.DailyMortalities
                .Where(d => d.ProductionCycleId == cycleId)
                .SumAsync(d => (int?)d.DeadCount) ?? 0;

            if (model.DeadCount <= 0 ||
                model.DeadCount > cycle.InitialChickCount - totalDead)
            {
                TempData["Error"] =
                    "عدد النافق أكبر من العدد المتبقي أو غير صحيح";

                return RedirectToAction(nameof(Details),
                    new { id = cycleId });
            }

            _db.DailyMortalities.Add(new DailyMortality
            {
                ProductionCycleId = cycleId,
                RecordDate = model.RecordDate,
                DeadCount = model.DeadCount,
                Notes = model.Notes?.Trim()
            });

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = "تم تسجيل النافق بنجاح";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] =
                "تعذر حفظ السجل. تحقق من عدم تكراره.";
        }

        return RedirectToAction(nameof(Details),
            new { id = cycleId });
    }

    // إنهاء دورة التربية
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var barn = await GetCurrentBarnAsync();
        if (barn == null)
            return Forbid();

        var cycle = await _db.ProductionCycles
            .FirstOrDefaultAsync(c =>
                c.Id == id && c.BarnId == barn.Id);

        if (cycle == null)
            return NotFound();

        if (cycle.Status != "Active")
        {
            TempData["Error"] = "الدورة منتهية مسبقاً";
            return RedirectToAction(nameof(Details), new { id });
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (today < cycle.StartDate)
        {
            TempData["Error"] =
                "لا يمكن إنهاء دورة قبل تاريخ بدايتها";
            return RedirectToAction(nameof(Details), new { id });
        }

        cycle.Status = "Completed";
        cycle.EndDate = today;

        await _db.SaveChangesAsync();

        TempData["Success"] = "تم إنهاء الدورة وحفظ سجلاتها";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> MonthlyReport(
        int? year, int? month)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        int selectedYear = year ?? DateTime.Today.Year;
        int selectedMonth = month ?? DateTime.Today.Month;

        if (selectedYear < 2000 || selectedYear > 2100 ||
            selectedMonth < 1 || selectedMonth > 12)
        {
            return BadRequest("الشهر أو السنة غير صحيحين");
        }

        var from = new DateOnly(
            selectedYear, selectedMonth, 1);

        var to = from.AddMonths(1);

        // الدورات التي بدأت خلال الشهر
        var started = await _db.ProductionCycles
            .AsNoTracking()
            .Where(c =>
                c.BarnId == barn.Id &&
                c.StartDate >= from &&
                c.StartDate < to)
            .ToListAsync();

        // الدورات التي انتهت خلال الشهر
        int completed = await _db.ProductionCycles
            .CountAsync(c =>
                c.BarnId == barn.Id &&
                c.Status == "Completed" &&
                c.EndDate >= from &&
                c.EndDate < to);

        // النفوق المسجل خلال الشهر
        var records = await _db.DailyMortalities
            .AsNoTracking()
            .Where(d =>
                d.ProductionCycle.BarnId == barn.Id &&
                d.RecordDate >= from &&
                d.RecordDate < to)
            .OrderBy(d => d.RecordDate)
            .Select(d => new MonthlyMortalityRow
            {
                Date = d.RecordDate,
                CycleName = d.ProductionCycle.CycleName,
                DeadCount = d.DeadCount
            })
            .ToListAsync();

        var model = new MonthlyReportViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            BarnName = barn.Name,
            StartedCycles = started.Count,
            InitialChicks = started.Sum(c => c.InitialChickCount),
            CompletedCycles = completed,
            TotalDead = records.Sum(r => r.DeadCount),
            Records = records
        };

        return View(model);
    }

}
