using System;
using System.Linq;
using System.Threading.Tasks;
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize]
public sealed class OperationsCenterController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public OperationsCenterController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> Index()
    {
        var userId = _users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var barn = await _db.BarnAssignments.AsNoTracking()
            .Where(a => a.UserId == userId && a.Barn.IsActive)
            .Select(a => new { a.BarnId, BarnName = a.Barn.Name })
            .SingleOrDefaultAsync();
        if (barn == null) return Forbid();
        int barnId = barn.BarnId;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dueLimit = today.AddDays(7);
        var vm = new OperationsCenterViewModel { BarnName = barn.BarnName, Today = today };

        vm.DraftInvoices = await _db.Invoices.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted && x.Status == "Draft");
        vm.PostedInvoices = await _db.Invoices.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted && x.Status == "Posted");
        vm.PendingCheques = await _db.Cheques.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted && (x.Status == "Pending" || x.Status == "Deposited"));
        vm.OverdueCheques = await _db.Cheques.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted && (x.Status == "Pending" || x.Status == "Deposited") && x.DueDate < today);
        vm.DueSoonCheques = await _db.Cheques.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted && (x.Status == "Pending" || x.Status == "Deposited") && x.DueDate >= today && x.DueDate <= dueLimit);
        vm.LowStockItems = await _db.FarmStockItems.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && x.IsActive && !x.IsDeleted && x.QuantityOnHand <= x.MinimumQuantity);
        vm.ActiveCycles = await _db.ProductionCycles.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && x.Status == "Active");
        vm.Parties = await _db.Parties.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && !x.IsDeleted);
        vm.PostedJournalEntries = await _db.JournalEntries.AsNoTracking().CountAsync(x =>
            x.BarnId == barnId && x.Status == "Posted");

        // Includes reversing entries: posted journal totals must never exclude reversal lines.
        var totals = await _db.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.BarnId == barnId && l.JournalEntry.Status == "Posted")
            .GroupBy(l => l.JournalEntryId)
            .Select(g => new { Id = g.Key, Debit = g.Sum(l => l.Debit), Credit = g.Sum(l => l.Credit) })
            .ToListAsync();
        vm.PostedDebits = totals.Sum(x => x.Debit);
        vm.PostedCredits = totals.Sum(x => x.Credit);
        vm.UnbalancedJournalEntries = totals.Count(x => x.Debit != x.Credit);

        if (vm.UnbalancedJournalEntries > 0)
            vm.Notices.Add(new OperationsNotice { Category = "accounting", Severity = "danger", Title = "قيود غير متوازنة", Description = $"يوجد {vm.UnbalancedJournalEntries} قيد/قيود مُرحّلة لا يتساوى فيها المدين مع الدائن. راجعها قبل الاعتماد على التقارير.", Controller = "JournalEntries" });
        if (vm.OverdueCheques > 0)
            vm.Notices.Add(new OperationsNotice { Category = "cheques", Severity = "danger", Title = "شيكات متأخرة", Description = $"يوجد {vm.OverdueCheques} شيك/شيكات تجاوزت تاريخ الاستحقاق ولم تُسَوَّ بعد.", Controller = "Cheques" });
        if (vm.DueSoonCheques > 0)
            vm.Notices.Add(new OperationsNotice { Category = "cheques", Severity = "warning", Title = "شيكات تستحق خلال أسبوع", Description = $"عددها {vm.DueSoonCheques}، راجع المواعيد والحالة البنكية.", Controller = "Cheques" });
        if (vm.LowStockItems > 0)
            vm.Notices.Add(new OperationsNotice { Category = "stock", Severity = "warning", Title = "أصناف منخفضة المخزون", Description = $"يوجد {vm.LowStockItems} صنف/أصناف عند الحد الأدنى أو أقل.", Controller = "FarmOperations" });
        if (vm.DraftInvoices > 0)
            vm.Notices.Add(new OperationsNotice { Category = "invoices", Severity = "info", Title = "فواتير بانتظار المراجعة", Description = $"لديك {vm.DraftInvoices} فاتورة/فواتير مسودة لم تُرحّل.", Controller = "Invoices" });
        if (vm.Notices.Count == 0)
            vm.Notices.Add(new OperationsNotice { Category = "general", Severity = "success", Title = "لا توجد تنبيهات تشغيلية حالياً", Description = "المؤشرات التي يراقبها هذا القسم لا تُظهر حالات تتطلب متابعة الآن.", Controller = "Dashboard" });
        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Admin()
    {
        var vm = new AdminOperationsViewModel();
        vm.Barns = await _db.Barns.AsNoTracking().CountAsync();
        vm.ActiveBarns = await _db.Barns.AsNoTracking().CountAsync(x => x.IsActive);
        vm.AssignedEmployees = await _db.BarnAssignments.AsNoTracking().CountAsync();
        vm.UnassignedBarns = await _db.Barns.AsNoTracking().CountAsync(b =>
            ! _db.BarnAssignments.Any(a => a.BarnId == b.Id));
        return View(vm);
    }
}
