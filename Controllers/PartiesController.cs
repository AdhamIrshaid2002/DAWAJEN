
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public class PartiesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public PartiesController(
		ApplicationDbContext db,
		UserManager<ApplicationUser> users)
	{
		_db = db;
		_users = users;
	}

	private async Task<int?> GetBarnIdAsync()
	{
		string? userId = _users.GetUserId(User);

		if (string.IsNullOrWhiteSpace(userId))
			return null;

		return await _db.BarnAssignments
			.AsNoTracking()
			.Where(a => a.UserId == userId && a.Barn.IsActive)
			.Select(a => (int?)a.BarnId)
			.SingleOrDefaultAsync();
	}

	private static string? Clean(string? value)
	{
		return string.IsNullOrWhiteSpace(value)
			? null
			: value.Trim();
	}

	private static void CopyToParty(
		PartyFormViewModel model, Party party)
	{
		party.Name = model.Name.Trim();
		party.CompanyName = Clean(model.CompanyName);
		party.Phone = Clean(model.Phone);
		party.AlternativePhone = Clean(model.AlternativePhone);
		party.Email = Clean(model.Email);
		party.Address = Clean(model.Address);
		party.TaxNumber = Clean(model.TaxNumber);
		party.IsSupplier = model.IsSupplier;
		party.IsCustomer = model.IsCustomer;
		party.CreditLimit = model.CreditLimit;
		party.Notes = Clean(model.Notes);
	}

	private static PartyFormViewModel ToForm(Party party)
	{
		return new PartyFormViewModel
		{
			Id = party.Id,
			Name = party.Name,
			CompanyName = party.CompanyName,
			Phone = party.Phone,
			AlternativePhone = party.AlternativePhone,
			Email = party.Email,
			Address = party.Address,
			TaxNumber = party.TaxNumber,
			IsSupplier = party.IsSupplier,
			IsCustomer = party.IsCustomer,
			CreditLimit = party.CreditLimit,
			Notes = party.Notes,
			IsActive = party.IsActive
		};
	}

	// قائمة الموردين والعملاء
	[HttpGet]
	public async Task<IActionResult> Index(
		string? type, string? search)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var query = _db.Parties
			.AsNoTracking()
			.Where(p =>
				p.BarnId == barnId.Value &&
				!p.IsDeleted);

		if (type == "supplier")
			query = query.Where(p => p.IsSupplier);
		else if (type == "customer")
			query = query.Where(p => p.IsCustomer);
		else
			type = "all";

		search = search?.Trim();

		if (!string.IsNullOrWhiteSpace(search))
		{
			query = query.Where(p =>
				p.Name.Contains(search) ||
				(p.CompanyName != null &&
				 p.CompanyName.Contains(search)) ||
				(p.Phone != null &&
				 p.Phone.Contains(search)));
		}

		ViewBag.Type = type;
		ViewBag.Search = search;

		var parties = await query
			.OrderBy(p => p.Name)
			.ToListAsync();

		return View(parties);
	}

	[HttpGet]
	public async Task<IActionResult> Create(string? type)
	{
		if (await GetBarnIdAsync() == null)
			return Forbid();

		var model = new PartyFormViewModel
		{
			IsSupplier = type == "supplier",
			IsCustomer = type == "customer",
			IsActive = true
		};

		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(
		PartyFormViewModel model)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		if (!ModelState.IsValid)
			return View(model);

		var party = new Party
		{
			BarnId = barnId.Value,
			IsDeleted = false
		};

		CopyToParty(model, party);
		party.IsActive = model.IsActive;

		_db.Parties.Add(party);
		await _db.SaveChangesAsync();

		TempData["Success"] = "تمت إضافة الطرف بنجاح";

		return RedirectToAction(
			nameof(Details), new { id = party.Id });
	}

	[HttpGet]
	public async Task<IActionResult> Details(int id)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var party = await _db.Parties
			.AsNoTracking()
			.FirstOrDefaultAsync(p =>
				p.Id == id &&
				p.BarnId == barnId.Value &&
				!p.IsDeleted);

		if (party == null)
			return NotFound();

		return View(party);
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int id)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var party = await _db.Parties
			.AsNoTracking()
			.FirstOrDefaultAsync(p =>
				p.Id == id &&
				p.BarnId == barnId.Value &&
				!p.IsDeleted);

		if (party == null)
			return NotFound();

		return View(ToForm(party));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(
		int id, PartyFormViewModel model)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		if (id != model.Id)
			return BadRequest();

		var party = await _db.Parties
			.FirstOrDefaultAsync(p =>
				p.Id == id &&
				p.BarnId == barnId.Value &&
				!p.IsDeleted);

		if (party == null)
			return NotFound();

		if (!ModelState.IsValid)
			return View(model);

		CopyToParty(model, party);
		party.IsActive = model.IsActive;

		await _db.SaveChangesAsync();

		TempData["Success"] = "تم تحديث البيانات بنجاح";

		return RedirectToAction(
			nameof(Details), new { id = party.Id });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> ToggleStatus(int id)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var party = await _db.Parties
			.FirstOrDefaultAsync(p =>
				p.Id == id &&
				p.BarnId == barnId.Value &&
				!p.IsDeleted);

		if (party == null)
			return NotFound();

		party.IsActive = !party.IsActive;

		await _db.SaveChangesAsync();

		TempData["Success"] = party.IsActive
			? "تم تفعيل الطرف"
			: "تم إيقاف الطرف";

		return RedirectToAction(
			nameof(Details), new { id });
	}

	// حذف المورد أو العميل داخل بركس الموظف فقط
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		int? barnId = await GetBarnIdAsync();
		string? userId = _users.GetUserId(User);

		if (barnId == null ||
			string.IsNullOrWhiteSpace(userId))
		{
			return Forbid();
		}

		int updated = await _db.Parties
			.Where(p =>
				p.Id == id &&
				p.BarnId == barnId.Value &&
				!p.IsDeleted)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(p => p.IsDeleted, true)
				.SetProperty(p => p.IsActive, false)
				.SetProperty(p => p.DeletedAtUtc, DateTime.UtcNow)
				.SetProperty(p => p.DeletedByUserId, userId));

		if (updated == 0)
		{
			TempData["Error"] =
				"تعذر حذف السجل. قد يكون محذوفاً مسبقاً.";

			return RedirectToAction(nameof(Index));
		}

		TempData["Success"] =
			"تم حذف المورد أو العميل من القائمة بنجاح.";

		return RedirectToAction(nameof(Index));
	}
}
