using System;
using System.Linq;
using Dawajen.Data;
using Dawajen.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    { _db = db; _users = users; }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("SuperAdmin"))
        {
            ViewBag.BarnsCount = await _db.Barns.CountAsync();
            ViewBag.CustomersCount = (await _users.GetUsersInRoleAsync("Employee")).Count;
            return View("Admin");
        }
        if (!User.IsInRole("Employee")) return Forbid();
        var userId = _users.GetUserId(User);
        var assignment = await _db.BarnAssignments.AsNoTracking().Include(a => a.Barn)
            .FirstOrDefaultAsync(a => a.UserId == userId && a.Barn.IsActive);
        if (assignment == null) return View("NoBarn");
        int barnId = assignment.BarnId;
        ViewBag.BarnName = assignment.Barn.Name;
        ViewBag.BarnId = barnId;
        var now = DateOnly.FromDateTime(DateTime.Today);
        var firstDay = now.AddDays(-29);

        ViewBag.ActiveCycles = await _db.ProductionCycles.CountAsync(c => c.BarnId == barnId && c.Status == "Active");
        ViewBag.InitialChicks = await _db.ProductionCycles.Where(c => c.BarnId == barnId && c.Status == "Active")
            .SumAsync(c => (int?)c.InitialChickCount) ?? 0;
        ViewBag.StockCount = await _db.FarmStockItems.CountAsync(x => x.BarnId == barnId && x.IsActive && !x.IsDeleted);
        ViewBag.LowStock = await _db.FarmStockItems.CountAsync(x => x.BarnId == barnId && x.IsActive && !x.IsDeleted && x.QuantityOnHand <= x.MinimumQuantity);
        ViewBag.DraftCount = await _db.Invoices.CountAsync(x => x.BarnId == barnId && x.Status == "Draft" && !x.IsDeleted);
        ViewBag.DueCheques = await _db.Cheques.CountAsync(x => x.BarnId == barnId && !x.IsDeleted &&
            (x.Status == "Pending" || x.Status == "Deposited") && x.DueDate <= now.AddDays(7));
        ViewBag.SalesTotal = await _db.InvoiceLines.Where(x => x.Invoice.BarnId == barnId &&
            x.Invoice.Type == "Sale" && x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted)
            .SumAsync(x => (decimal?)(x.Quantity * x.UnitPrice)) ?? 0m;
        ViewBag.PurchasesTotal = await _db.InvoiceLines.Where(x => x.Invoice.BarnId == barnId &&
            x.Invoice.Type == "Purchase" && x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted)
            .SumAsync(x => (decimal?)(x.Quantity * x.UnitPrice)) ?? 0m;

        var daily = await _db.InvoiceLines.AsNoTracking()
            .Where(x => x.Invoice.BarnId == barnId && x.Invoice.Type == "Sale" &&
                x.Invoice.Status == "Posted" && !x.Invoice.IsDeleted &&
                x.Invoice.InvoiceDate >= firstDay && x.Invoice.InvoiceDate <= now)
            .GroupBy(x => x.Invoice.InvoiceDate)
            .Select(g => new { Date = g.Key, Amount = g.Sum(x => x.Quantity * x.UnitPrice) })
            .ToListAsync();
        var lookup = daily.ToDictionary(x => x.Date, x => x.Amount);
        var series = Enumerable.Range(0,30).Select(i => lookup.GetValueOrDefault(firstDay.AddDays(i),0m));
        ViewBag.SalesSeries = string.Join(",", series.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        return View("Employee");
    }
}
