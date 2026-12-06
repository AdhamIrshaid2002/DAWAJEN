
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
public class MoneyAccountsController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public MoneyAccountsController(
		ApplicationDbContext db,
		UserManager<ApplicationUser> users)
	{
		_db = db;
		_users = users;
	}

	private async Task<int?> GetBarnIdAsync()
	{
		var userId = _users.GetUserId(User);

		if (string.IsNullOrWhiteSpace(userId))
			return null;

		return await _db.BarnAssignments
			.AsNoTracking()
			.Where(x =>
				x.UserId == userId &&
				x.Barn.IsActive)
			.Select(x => (int?)x.BarnId)
			.SingleOrDefaultAsync();
	}

	private async Task LoadAccountsAsync(
		int barnId, string kind)
	{
		string prefix = kind == "Bank" ? "112" : "111";

		var assignedIds = await _db.MoneyAccounts
			.AsNoTracking()
			.Where(x => x.BarnId == barnId)
			.Select(x => x.AccountingAccountId)
			.ToListAsync();

		ViewBag.AccountOptions = await _db.AccountingAccounts
			.AsNoTracking()
			.Where(x =>
				x.BarnId == barnId &&
				x.IsActive &&
				x.IsPosting &&
				x.AccountType == "Asset" &&
				x.Code.StartsWith(prefix) &&
				!assignedIds.Contains(x.Id))
			.OrderBy(x => x.Code)
			.Select(x => new SelectListItem
			{
				Value = x.Id.ToString(),
				Text = x.Code + " - " + x.Name
			})
			.ToListAsync();
	}

	// عرض الصناديق والبنوك مع أرصدتها
	[HttpGet]
	public async Task<IActionResult> Index()
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var accounts = await _db.MoneyAccounts
			.AsNoTracking()
			.Include(x => x.AccountingAccount)
			.Where(x => x.BarnId == barnId.Value)
			.OrderBy(x => x.Kind)
			.ThenBy(x => x.Name)
			.ToListAsync();

		// الأرصدة من القيود المرحّلة للبركس فقط
		var balances = await _db.JournalEntries
			.AsNoTracking()
			.Where(x =>
				x.BarnId == barnId.Value &&
				x.Status == "Posted")
			.SelectMany(x => x.Lines)
			.GroupBy(x => x.AccountingAccountId)
			.Select(g => new
			{
				AccountingAccountId = g.Key,
				Balance = g.Sum(
					line => line.Debit - line.Credit)
			})
			.ToDictionaryAsync(
				x => x.AccountingAccountId,
				x => x.Balance);

		ViewBag.AccountBalances = balances;

		ViewBag.TotalCash = accounts
			.Where(x => x.Kind == "Cash")
			.Sum(x => balances.TryGetValue(
				x.AccountingAccountId, out var balance)
					? balance : 0m);

		ViewBag.TotalBank = accounts
			.Where(x => x.Kind == "Bank")
			.Sum(x => balances.TryGetValue(
				x.AccountingAccountId, out var balance)
					? balance : 0m);

		return View(accounts);
	}

	[HttpGet]
	public async Task<IActionResult> Create(
		string kind = "Cash")
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		if (kind != "Cash" && kind != "Bank")
			kind = "Cash";

		var model = new MoneyAccountCreateViewModel
		{
			Kind = kind
		};

		await LoadAccountsAsync(barnId.Value, model.Kind);

		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(
		MoneyAccountCreateViewModel model)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		if (model.Kind != "Cash" && model.Kind != "Bank")
			return BadRequest();

		string prefix = model.Kind == "Bank"
			? "112" : "111";

		if (ModelState.IsValid)
		{
			var account = await _db.AccountingAccounts
				.AsNoTracking()
				.FirstOrDefaultAsync(x =>
					x.Id == model.AccountingAccountId &&
					x.BarnId == barnId.Value &&
					x.IsActive &&
					x.IsPosting &&
					x.AccountType == "Asset" &&
					x.Code.StartsWith(prefix));

			if (account == null)
			{
				ModelState.AddModelError(
					nameof(model.AccountingAccountId),
					"الحساب المحاسبي غير صحيح");
			}
			else
			{
				bool accountInUse = await _db.MoneyAccounts
					.AnyAsync(x =>
						x.AccountingAccountId ==
							model.AccountingAccountId);

				bool nameInUse = await _db.MoneyAccounts
					.AnyAsync(x =>
						x.BarnId == barnId.Value &&
						x.Kind == model.Kind &&
						x.Name == model.Name.Trim());

				if (accountInUse)
				{
					ModelState.AddModelError(
						nameof(model.AccountingAccountId),
						"هذا الحساب مرتبط بصندوق أو بنك مسبقاً");
				}
				else if (nameInUse)
				{
					ModelState.AddModelError(
						nameof(model.Name),
						"هذا الاسم مستخدم مسبقاً");
				}
				else
				{
					var moneyAccount = new MoneyAccount
					{
						BarnId = barnId.Value,
						Name = model.Name.Trim(),
						Kind = model.Kind,
						AccountingAccountId =
							model.AccountingAccountId,
						BankName = model.Kind == "Bank"
							? model.BankName?.Trim()
							: null,
						BankAccountNumber = model.Kind == "Bank"
							? model.BankAccountNumber?.Trim()
							: null,
						IsActive = true
					};

					_db.MoneyAccounts.Add(moneyAccount);

					try
					{
						await _db.SaveChangesAsync();

						TempData["Success"] =
							"تم إنشاء الصندوق أو الحساب البنكي بنجاح";

						return RedirectToAction(nameof(Index));
					}
					catch (DbUpdateException)
					{
						ModelState.AddModelError(
							string.Empty,
							"تعذر الحفظ. تحقق من الاسم والحساب المحاسبي.");
					}
				}
			}
		}

		await LoadAccountsAsync(barnId.Value, model.Kind);

		return View(model);
	}
}
