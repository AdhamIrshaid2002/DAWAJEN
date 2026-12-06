
using Dawajen.Data;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class BarnsController : Controller
{
    private readonly ApplicationDbContext _db;

    public BarnsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var barns = await _db.Barns
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BarnListItemViewModel
            {
                Id = b.Id,
                Name = b.Name,
                Capacity = b.Capacity,
                IsActive = b.IsActive,

                IsAssigned = _db.BarnAssignments
                    .Any(a => a.BarnId == b.Id),

                CustomerId = _db.BarnAssignments
                    .Where(a => a.BarnId == b.Id)
                    .Select(a => a.UserId)
                    .FirstOrDefault(),

                CustomerName = _db.BarnAssignments
                    .Where(a => a.BarnId == b.Id)
                    .Select(a => a.User.FullName)
                    .FirstOrDefault(),

                CustomerEmail = _db.BarnAssignments
                    .Where(a => a.BarnId == b.Id)
                    .Select(a => a.User.Email)
                    .FirstOrDefault(),

                CustomerIsLocked = _db.BarnAssignments
                    .Where(a => a.BarnId == b.Id)
                    .Select(a =>
                        a.User.LockoutEnabled &&
                        a.User.LockoutEnd != null &&
                        a.User.LockoutEnd > DateTimeOffset.UtcNow)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return View(barns);
    }
	[HttpGet]
	public async Task<IActionResult> EditCapacity(int id)
	{
		var barn = await _db.Barns.FindAsync(id);
		if (barn == null) return NotFound();

		return View(barn);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> EditCapacity(
		int id, int? capacity)
	{
		var barn = await _db.Barns.FindAsync(id);
		if (barn == null) return NotFound();

		if (capacity.HasValue && capacity.Value <= 0)
		{
			ModelState.AddModelError(
				"capacity",
				"السعة يجب أن تكون أكبر من صفر");
		}

		if (!ModelState.IsValid)
			return View(barn);

		barn.Capacity = capacity;
		await _db.SaveChangesAsync();

		TempData["Success"] = "تم تحديث سعة البركس بنجاح";
		return RedirectToAction(nameof(Index));
	}
}
