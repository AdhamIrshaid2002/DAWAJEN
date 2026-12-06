
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public class OpeningBalancesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public OpeningBalancesController(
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

	private async Task LoadOptionsAsync(
		OpeningBalanceCreateViewModel model,
		int barnId)
	{
		// الصناديق والبنوك التي لم يُسجل لها
		// رصيد افتتاحي ولم توجد عليها حركات مُرحّلة
		var usedAccountIds = await _db.JournalEntries
			.AsNoTracking()
			.Where(x =>
				x.BarnId == barnId &&
				x.Status == "Posted")
			.SelectMany(x => x.Lines)
			.Select(x => x.AccountingAccountId)
			.Distinct()
			.ToListAsync();

		var openedMoneyIds = await _db.OpeningBalances
			.AsNoTracking()
			.Where(x => x.BarnId == barnId)
			.Select(x => x.MoneyAccountId)
			.ToListAsync();

		model.MoneyAccounts = await _db.MoneyAccounts
			.AsNoTracking()
			.Where(x =>
				x.BarnId == barnId &&
				x.IsActive &&
				x.AccountingAccount.BarnId == barnId &&
				x.AccountingAccount.IsActive &&
				x.AccountingAccount.IsPosting &&
				!openedMoneyIds.Contains(x.Id) &&
				!usedAccountIds.Contains(
					x.AccountingAccountId))
			.OrderBy(x => x.Name)
			.Select(x => new SelectListItem
			{
				Value = x.Id.ToString(),
				Text = x.Name + " - " +
					x.AccountingAccount.Code
			})
			.ToListAsync();

		// في هذه المرحلة نستخدم حقوق الملكية
		// عندما يكون مصدر المبلغ مساهمة المالك
		model.CounterAccounts =
			await _db.AccountingAccounts
				.AsNoTracking()
				.Where(x =>
					x.BarnId == barnId &&
					x.IsActive &&
					x.IsPosting &&
					x.AccountType == "Equity")
				.OrderBy(x => x.Code)
				.Select(x => new SelectListItem
				{
					Value = x.Id.ToString(),
					Text = x.Code + " - " + x.Name
				})
				.ToListAsync();
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var balances = await _db.OpeningBalances
			.AsNoTracking()
			.Include(x => x.MoneyAccount)
			.Include(x => x.CounterAccountingAccount)
			.Where(x => x.BarnId == barnId.Value)
			.OrderByDescending(x => x.OpeningDate)
			.ThenByDescending(x => x.Id)
			.ToListAsync();

		return View(balances);
	}

	[HttpGet]
	public async Task<IActionResult> Create(
		int? moneyAccountId)
	{
		var barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		var model = new OpeningBalanceCreateViewModel
		{
			MoneyAccountId = moneyAccountId ?? 0,
			OpeningDate = DateOnly.FromDateTime(
				DateTime.Today)
		};

		await LoadOptionsAsync(model, barnId.Value);

		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(
		OpeningBalanceCreateViewModel model)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);

		if (barnId == null ||
			string.IsNullOrWhiteSpace(userId))
			return Forbid();

		if (!ModelState.IsValid)
		{
			await LoadOptionsAsync(model, barnId.Value);
			return View(model);
		}

		await using var transaction =
			await _db.Database.BeginTransactionAsync(
				IsolationLevel.Serializable);

		// التحقق مجدداً داخل المعاملة
		var moneyAccount = await _db.MoneyAccounts
			.AsNoTracking()
			.Include(x => x.AccountingAccount)
			.FirstOrDefaultAsync(x =>
				x.Id == model.MoneyAccountId &&
				x.BarnId == barnId.Value &&
				x.IsActive &&
				x.AccountingAccount.BarnId ==
					barnId.Value &&
				x.AccountingAccount.IsActive &&
				x.AccountingAccount.IsPosting);

		var counter = await _db.AccountingAccounts
			.AsNoTracking()
			.FirstOrDefaultAsync(x =>
				x.Id == model.CounterAccountingAccountId &&
				x.BarnId == barnId.Value &&
				x.IsActive &&
				x.IsPosting &&
				x.AccountType == "Equity");

		if (moneyAccount == null)
		{
			ModelState.AddModelError(
				nameof(model.MoneyAccountId),
				"الصندوق أو البنك غير صالح.");
		}

		if (counter == null)
		{
			ModelState.AddModelError(
				nameof(model.CounterAccountingAccountId),
				"اختر حساب حقوق ملكية صالحاً.");
		}

		if (moneyAccount != null &&
			counter != null &&
			moneyAccount.AccountingAccountId ==
				counter.Id)
		{
			ModelState.AddModelError(
				"",
				"لا يمكن استخدام نفس الحساب في طرفي القيد.");
		}

		if (moneyAccount != null)
		{
			var openingExists =
				await _db.OpeningBalances.AnyAsync(x =>
					x.MoneyAccountId == moneyAccount.Id);

			if (openingExists)
			{
				ModelState.AddModelError(
					"",
					"تم تسجيل رصيد افتتاحي لهذا الحساب مسبقاً.");
			}

			var hasPostedMovements =
				await _db.JournalEntries
					.AsNoTracking()
					.Where(x =>
						x.BarnId == barnId.Value &&
						x.Status == "Posted")
					.SelectMany(x => x.Lines)
					.AnyAsync(x =>
						x.AccountingAccountId ==
						moneyAccount.AccountingAccountId);

			if (hasPostedMovements)
			{
				ModelState.AddModelError(
					"",
					"الحساب يحتوي على حركات مُرحّلة. " +
					"لا يمكن تسجيل رصيد افتتاحي جديد له.");
			}
		}

		if (!ModelState.IsValid)
		{
			await transaction.RollbackAsync();
			await LoadOptionsAsync(model, barnId.Value);
			return View(model);
		}

		var reference = "OB-" +
			Guid.NewGuid().ToString("N")[..16];

		var journal = new JournalEntry
		{
			BarnId = barnId.Value,
			EntryDate = model.OpeningDate,
			Description = model.Description.Trim(),
			ReferenceNumber = reference,
			Status = "Posted",
			PostedAt = DateTime.UtcNow,

			Lines = new List<JournalEntryLine>
			{
				new()
				{
					AccountingAccountId =
						moneyAccount!.AccountingAccountId,
					Debit = model.Amount,
					Credit = 0m
				},
				new()
				{
					AccountingAccountId = counter!.Id,
					Debit = 0m,
					Credit = model.Amount
				}
			}
		};

		var openingBalance = new OpeningBalance
		{
			BarnId = barnId.Value,
			MoneyAccountId = moneyAccount!.Id,
			CounterAccountingAccountId = counter!.Id,
			OpeningDate = model.OpeningDate,
			Amount = model.Amount,
			Description = model.Description.Trim(),
			JournalEntry = journal,
			CreatedByUserId = userId,
			CreatedAtUtc = DateTime.UtcNow
		};

		_db.OpeningBalances.Add(openingBalance);

		try
		{
			await _db.SaveChangesAsync();
			await transaction.CommitAsync();

			TempData["Success"] =
				"تم تسجيل الرصيد الافتتاحي والقيد بنجاح.";

			return RedirectToAction(nameof(Index));
		}
		catch (DbUpdateException)
		{
			await transaction.RollbackAsync();

			_db.ChangeTracker.Clear();

			ModelState.AddModelError(
				"",
				"تعذر الحفظ. ربما تم تسجيل رصيد " +
				"افتتاحي للحساب من عملية أخرى.");

			await LoadOptionsAsync(model, barnId.Value);
			return View(model);
		}
	}
}
