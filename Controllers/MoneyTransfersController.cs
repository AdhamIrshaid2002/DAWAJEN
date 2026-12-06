using System;
using System.Data;
using System.Linq;
using System.Collections.Generic;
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
public class MoneyTransfersController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _userManager;

	public MoneyTransfersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
	{
		_db = db;
		_userManager = userManager;
	}

	private async Task<int?> CurrentBarnIdAsync()
	{
		var userId = _userManager.GetUserId(User);
		if (string.IsNullOrWhiteSpace(userId)) return null;

		return await _db.BarnAssignments.AsNoTracking()
			.Where(x => x.UserId == userId && x.Barn.IsActive)
			.Select(x => (int?)x.BarnId)
			.SingleOrDefaultAsync();
	}

	private async Task LoadAccountsAsync(MoneyTransferCreateViewModel model, int barnId)
	{
		var accounts = await _db.MoneyAccounts.AsNoTracking()
			.Where(x => x.BarnId == barnId && x.IsActive &&
						x.AccountingAccount.BarnId == barnId &&
						x.AccountingAccount.IsActive && x.AccountingAccount.IsPosting)
			.OrderBy(x => x.Name)
			.Select(x => new { x.Id, x.Name, x.Kind })
			.ToListAsync();

		model.MoneyAccounts = accounts.Select(x => new SelectListItem
		{
			Value = x.Id.ToString(),
			Text = x.Name + (x.Kind == "Bank" ? " - بنك" : " - صندوق")
		}).ToList();
	}

	private async Task<decimal> GetAccountBalanceAsync(int barnId, int accountingAccountId)
	{
		return await _db.JournalEntries.AsNoTracking()
			.Where(entry => entry.BarnId == barnId && entry.Status == "Posted")
			.SelectMany(entry => entry.Lines)
			.Where(line => line.AccountingAccountId == accountingAccountId)
			.SumAsync(line => (decimal?)(line.Debit - line.Credit)) ?? 0m;
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		var transfers = await _db.MoneyTransfers.AsNoTracking()
			.Include(x => x.FromMoneyAccount)
			.Include(x => x.ToMoneyAccount)
			.Where(x => x.BarnId == barnId.Value && !x.IsDeleted)
			.OrderByDescending(x => x.TransferDate)
			.ThenByDescending(x => x.Id)
			.ToListAsync();

		return View(transfers);
	}

	[HttpGet]
	public async Task<IActionResult> Create()
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();
		var model = new MoneyTransferCreateViewModel();
		await LoadAccountsAsync(model, barnId.Value);
		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(MoneyTransferCreateViewModel model)
	{
		var barnId = await CurrentBarnIdAsync();
		var userId = _userManager.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();

		if (model.IdempotencyKey == Guid.Empty)
			ModelState.AddModelError(nameof(model.IdempotencyKey), "معرّف العملية غير صالح.");

		if (model.Amount <= 0 || decimal.Round(model.Amount, 2) != model.Amount)
			ModelState.AddModelError(nameof(model.Amount), "أدخل مبلغاً موجباً بمنزلتين عشريتين كحد أقصى.");

		if (model.FromMoneyAccountId == model.ToMoneyAccountId)
			ModelState.AddModelError(nameof(model.ToMoneyAccountId), "لا يمكن التحويل إلى نفس الحساب.");

		if (!ModelState.IsValid)
		{
			await LoadAccountsAsync(model, barnId.Value);
			return View(model);
		}

		await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
		await FinancialLockService.LockBarnAsync(_db, barnId.Value);

		var existingTransfer = await _db.MoneyTransfers.AsNoTracking()
			.FirstOrDefaultAsync(x => x.BarnId == barnId.Value && x.IdempotencyKey == model.IdempotencyKey);

		if (existingTransfer != null)
		{
			await transaction.CommitAsync();
			return RedirectToAction(nameof(Details), new { id = existingTransfer.Id });
		}

		var accounts = await _db.MoneyAccounts.AsNoTracking()
			.Where(x => x.BarnId == barnId.Value && x.IsActive &&
						x.AccountingAccount.BarnId == barnId.Value &&
						x.AccountingAccount.IsActive && x.AccountingAccount.IsPosting &&
						(x.Id == model.FromMoneyAccountId || x.Id == model.ToMoneyAccountId))
			.ToListAsync();

		var from = accounts.FirstOrDefault(x => x.Id == model.FromMoneyAccountId);
		var to = accounts.FirstOrDefault(x => x.Id == model.ToMoneyAccountId);

		if (from == null || to == null)
			ModelState.AddModelError("", "اختر حسابين نشطين تابعين لنفس البركس.");
		else if (from.AccountingAccountId == to.AccountingAccountId)
			ModelState.AddModelError("", "الحساب المحاسبي المصدر والوجهة يجب أن يختلفا.");

		if (!ModelState.IsValid)
		{
			await transaction.RollbackAsync();
			await LoadAccountsAsync(model, barnId.Value);
			return View(model);
		}

		decimal availableBalance = await GetAccountBalanceAsync(barnId.Value, from!.AccountingAccountId);
		if (availableBalance < model.Amount)
		{
			await transaction.RollbackAsync();
			ModelState.AddModelError(nameof(model.Amount),
				$"الرصيد غير كافٍ. الرصيد الدفتري الحالي: {availableBalance:N2} ₪، والمبلغ المطلوب: {model.Amount:N2} ₪.");
			await LoadAccountsAsync(model, barnId.Value);
			return View(model);
		}

		var reference = "TR-" + Guid.NewGuid().ToString("N")[..16];
		var journal = new JournalEntry
		{
			BarnId = barnId.Value,
			EntryDate = model.TransferDate,
			Description = "تحويل مالي: " + from.Name + " إلى " + to!.Name + " - " + model.Description.Trim(),
			ReferenceNumber = reference,
			Status = "Posted",
			PostedAt = DateTime.UtcNow,
			Lines = new List<JournalEntryLine>
			{
				new() { AccountingAccountId = to.AccountingAccountId, Debit = model.Amount, Credit = 0m },
				new() { AccountingAccountId = from.AccountingAccountId, Debit = 0m, Credit = model.Amount }
			}
		};

		var transfer = new MoneyTransfer
		{
			BarnId = barnId.Value,
			TransferDate = model.TransferDate,
			FromMoneyAccountId = from.Id,
			ToMoneyAccountId = to.Id,
			Amount = model.Amount,
			Description = model.Description.Trim(),
			ReferenceNumber = model.ReferenceNumber?.Trim(),
			JournalEntry = journal,
			IdempotencyKey = model.IdempotencyKey,
			CreatedByUserId = userId,
			CreatedAtUtc = DateTime.UtcNow,
			IsDeleted = false
		};

		_db.MoneyTransfers.Add(transfer);
		try
		{
			await _db.SaveChangesAsync();
			await transaction.CommitAsync();
			TempData["Success"] = "تم التحويل وإنشاء القيد المحاسبي بنجاح.";
			return RedirectToAction(nameof(Details), new { id = transfer.Id });
		}
		catch (DbUpdateException)
		{
			await transaction.RollbackAsync();
			_db.ChangeTracker.Clear();
			ModelState.AddModelError("", "تعذر حفظ التحويل. تحقق من السجل قبل إعادة المحاولة.");
			await LoadAccountsAsync(model, barnId.Value);
			return View(model);
		}
	}

	[HttpGet]
	public async Task<IActionResult> Details(int id)
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		var transfer = await _db.MoneyTransfers.AsNoTracking()
			.Include(x => x.FromMoneyAccount)
			.Include(x => x.ToMoneyAccount)
			.Include(x => x.JournalEntry)
				.ThenInclude(x => x.Lines)
					.ThenInclude(x => x.AccountingAccount)
			.FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId.Value);

		if (transfer == null) return NotFound();
		return View(transfer);
	}

	// حذف ظاهري مع قيد عكسي؛ لا نحذف قيوداً مُرحّلة من قاعدة البيانات.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var barnId = await CurrentBarnIdAsync();
		var userId = _userManager.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();

		await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
		await FinancialLockService.LockBarnAsync(_db, barnId.Value);

		var transfer = await _db.MoneyTransfers
			.FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId.Value);

		if (transfer == null)
		{
			await transaction.RollbackAsync();
			return NotFound();
		}

		if (transfer.IsDeleted || transfer.ReversalJournalEntryId.HasValue)
		{
			await transaction.RollbackAsync();
			TempData["Error"] = "التحويل ملغى مسبقاً ولا يمكن إلغاؤه مرة أخرى.";
			return RedirectToAction(nameof(Index));
		}

		// نتحقق من الملكية حتى لو أصبحت الحسابات غير نشطة بعد تنفيذ التحويل.
		var from = await _db.MoneyAccounts.AsNoTracking().FirstOrDefaultAsync(x =>
			x.Id == transfer.FromMoneyAccountId && x.BarnId == barnId.Value &&
			x.AccountingAccount.BarnId == barnId.Value);
		var to = await _db.MoneyAccounts.AsNoTracking().FirstOrDefaultAsync(x =>
			x.Id == transfer.ToMoneyAccountId && x.BarnId == barnId.Value &&
			x.AccountingAccount.BarnId == barnId.Value);

		if (from == null || to == null || from.AccountingAccountId == to.AccountingAccountId)
		{
			await transaction.RollbackAsync();
			TempData["Error"] = "تعذر التحقق من حسابات التحويل المرتبطة بالبركس.";
			return RedirectToAction(nameof(Index));
		}

		var original = await _db.JournalEntries.AsNoTracking()
			.Include(x => x.Lines)
			.FirstOrDefaultAsync(x => x.Id == transfer.JournalEntryId && x.BarnId == barnId.Value && x.Status == "Posted");

		// نتحقق من أن القيد الأصلي هو فعلاً تحويل هذا المبلغ بين هذين الحسابين.
		if (original == null || original.Lines.Count != 2 ||
			original.Lines.Sum(x => x.Debit) != transfer.Amount ||
			original.Lines.Sum(x => x.Credit) != transfer.Amount ||
			!original.Lines.Any(x => x.AccountingAccountId == to.AccountingAccountId && x.Debit == transfer.Amount && x.Credit == 0m) ||
			!original.Lines.Any(x => x.AccountingAccountId == from.AccountingAccountId && x.Credit == transfer.Amount && x.Debit == 0m))
		{
			await transaction.RollbackAsync();
			TempData["Error"] = "لا يمكن إلغاء هذا التحويل: القيد الأصلي غير مطابق لبياناته.";
			return RedirectToAction(nameof(Index));
		}

		// عند الإلغاء سينخفض الحساب الذي استقبل المال؛ يجب أن يغطي مبلغ التحويل.
		decimal destinationBalance = await GetAccountBalanceAsync(barnId.Value, to.AccountingAccountId);
		if (destinationBalance < transfer.Amount)
		{
			await transaction.RollbackAsync();
			TempData["Error"] = $"لا يمكن حذف التحويل: رصيد الحساب المستلم {destinationBalance:N2} ₪ أقل من {transfer.Amount:N2} ₪.";
			return RedirectToAction(nameof(Index));
		}

		var reversal = new JournalEntry
		{
			BarnId = barnId.Value,
			EntryDate = DateOnly.FromDateTime(DateTime.Today),
			ReferenceNumber = "REV-TR-" + transfer.Id,
			Description = $"عكس تحويل مالي رقم {transfer.Id}: {from.Name} ← {to.Name}",
			Status = "Posted",
			PostedAt = DateTime.UtcNow,
			Lines = original.Lines.Select(x => new JournalEntryLine
			{
				AccountingAccountId = x.AccountingAccountId,
				Debit = x.Credit,
				Credit = x.Debit
			}).ToList()
		};

		_db.JournalEntries.Add(reversal);
		await _db.SaveChangesAsync();

		transfer.ReversalJournalEntryId = reversal.Id;
		transfer.IsDeleted = true;
		transfer.DeletedAtUtc = DateTime.UtcNow;
		transfer.DeletedByUserId = userId;
		await _db.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["Success"] = "تم إلغاء التحويل وعكس قيده المحاسبي، وإخفاؤه من السجل.";
		return RedirectToAction(nameof(Index));
	}
}
