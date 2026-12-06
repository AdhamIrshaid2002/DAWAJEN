using System;
using System.Data;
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
public class CashVouchersController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public CashVouchersController(
		ApplicationDbContext db,
		UserManager<ApplicationUser> users)
	{
		_db = db;
		_users = users;
	}

	private async Task<int?> CurrentBarnIdAsync()
	{
		var userId = _users.GetUserId(User);
		if (string.IsNullOrWhiteSpace(userId)) return null;

		return await _db.BarnAssignments.AsNoTracking()
			.Where(a => a.UserId == userId && a.Barn.IsActive)
			.Select(a => (int?)a.BarnId)
			.SingleOrDefaultAsync();
	}

	private static bool ValidType(string type) =>
		type is "Receipt" or "Payment";

	private static string[] AllowedCounterTypes(string type) =>
		type == "Receipt"
			? new[] { "Asset", "Liability", "Equity", "Revenue" }
			: new[] { "Asset", "Liability", "Equity", "Cost", "Expense" };

	private async Task LoadOptionsAsync(CashVoucherCreateViewModel model, int barnId)
	{
		model.MoneyAccounts = await _db.MoneyAccounts.AsNoTracking()
			.Where(a => a.BarnId == barnId && a.IsActive &&
						a.AccountingAccount.IsActive && a.AccountingAccount.IsPosting &&
						a.AccountingAccount.BarnId == barnId)
			.OrderBy(a => a.Kind).ThenBy(a => a.Name)
			.Select(a => new SelectListItem
			{
				Value = a.Id.ToString(),
				Text = (a.Kind == "Cash" ? "صندوق: " : "بنك: ") + a.Name
			}).ToListAsync();

		var moneyLedgerIds = _db.MoneyAccounts.AsNoTracking()
			.Where(m => m.BarnId == barnId)
			.Select(m => m.AccountingAccountId);

		var permittedTypes = AllowedCounterTypes(model.Type);
		model.CounterAccounts = await _db.AccountingAccounts.AsNoTracking()
			.Where(a => a.BarnId == barnId && a.IsActive && a.IsPosting &&
						permittedTypes.Contains(a.AccountType) &&
						!moneyLedgerIds.Contains(a.Id))
			.OrderBy(a => a.Code)
			.Select(a => new SelectListItem
			{
				Value = a.Id.ToString(),
				Text = a.Code + " - " + a.Name
			}).ToListAsync();

		model.Parties = await _db.Parties.AsNoTracking()
			.Where(p => p.BarnId == barnId && p.IsActive &&
						(model.Type == "Receipt" ? p.IsCustomer : p.IsSupplier))
			.OrderBy(p => p.Name)
			.Select(p => new SelectListItem
			{
				Value = p.Id.ToString(),
				Text = p.Name
			}).ToListAsync();
	}

	// الرصيد الدفتري للحساب داخل البركس، من القيود المُرحّلة فقط.
	private async Task<decimal> GetAccountBalanceAsync(
		int barnId, int accountingAccountId)
	{
		return await _db.JournalEntries.AsNoTracking()
			.Where(j => j.BarnId == barnId && j.Status == "Posted")
			.SelectMany(j => j.Lines)
			.Where(l => l.AccountingAccountId == accountingAccountId)
			.SumAsync(l => (decimal?)(l.Debit - l.Credit)) ?? 0m;
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		var vouchers = await _db.CashVouchers.AsNoTracking()
			.Include(v => v.MoneyAccount)
			.Include(v => v.Party)
			.Where(v => v.BarnId == barnId.Value && v.Status != "Reversed")
			.OrderByDescending(v => v.VoucherDate)
			.ThenByDescending(v => v.Id)
			.Take(200)
			.ToListAsync();

		return View(vouchers);
	}

	[HttpGet]
	public async Task<IActionResult> Create(string type = "Receipt")
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();
		if (!ValidType(type)) type = "Receipt";

		var model = new CashVoucherCreateViewModel { Type = type };
		await LoadOptionsAsync(model, barnId.Value);
		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(CashVoucherCreateViewModel model)
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();
		if (!ValidType(model.Type)) return BadRequest();

		if (model.IdempotencyKey == Guid.Empty)
			ModelState.AddModelError(nameof(model.IdempotencyKey), "معرّف السند غير صالح");

		if (model.Amount <= 0m || decimal.Round(model.Amount, 2) != model.Amount)
			ModelState.AddModelError(nameof(model.Amount), "المبلغ يجب أن يكون موجباً وبمنزلتين عشريتين كحد أقصى");

		if (ModelState.IsValid)
		{
			// لا نثق بأي BarnId أو حساب أو جهة مرسلة من المتصفح.
			var money = await _db.MoneyAccounts.AsNoTracking()
				.Include(m => m.AccountingAccount)
				.FirstOrDefaultAsync(m =>
					m.Id == model.MoneyAccountId &&
					m.BarnId == barnId.Value && m.IsActive &&
					m.AccountingAccount.BarnId == barnId.Value &&
					m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting);

			var counter = await _db.AccountingAccounts.AsNoTracking()
				.FirstOrDefaultAsync(a =>
					a.Id == model.CounterAccountingAccountId &&
					a.BarnId == barnId.Value && a.IsActive && a.IsPosting);

			Party? party = null;
			if (model.PartyId.HasValue)
			{
				party = await _db.Parties.AsNoTracking()
					.FirstOrDefaultAsync(p =>
						p.Id == model.PartyId.Value &&
						p.BarnId == barnId.Value && p.IsActive);
			}

			if (money == null)
				ModelState.AddModelError(nameof(model.MoneyAccountId), "الصندوق أو البنك غير صحيح أو غير نشط");

			if (counter == null || !AllowedCounterTypes(model.Type).Contains(counter.AccountType))
				ModelState.AddModelError(nameof(model.CounterAccountingAccountId), "الحساب المقابل غير صالح لهذا السند");

			if (money != null && counter != null && money.AccountingAccountId == counter.Id)
				ModelState.AddModelError(nameof(model.CounterAccountingAccountId), "لا يمكن اختيار الحساب نفسه على الطرفين");

			if (counter != null && await _db.MoneyAccounts.AnyAsync(m =>
					m.BarnId == barnId.Value && m.AccountingAccountId == counter.Id))
				ModelState.AddModelError(nameof(model.CounterAccountingAccountId), "لتحويل الأموال بين الصناديق سنستخدم سند تحويل منفصلاً");

			if (model.PartyId.HasValue && party == null)
				ModelState.AddModelError(nameof(model.PartyId), "الجهة غير موجودة في هذا البركس");

			if (party != null)
			{
				if (model.Type == "Receipt" && !party.IsCustomer)
					ModelState.AddModelError(nameof(model.PartyId), "سند قبض الذمم يتطلب عميلاً");
				if (model.Type == "Payment" && !party.IsSupplier)
					ModelState.AddModelError(nameof(model.PartyId), "سند صرف الذمم يتطلب مورداً");

				// مع جهة محددة: هذه النسخة تسجل تسوية ذمم فقط.
				// عمليات البيع/الشراء المباشر ستصدر من الفواتير لاحقاً.
				var expectedCode = model.Type == "Receipt" ? "1140" : "2110";
				if (counter?.Code != expectedCode)
					ModelState.AddModelError(nameof(model.CounterAccountingAccountId),
						$"عند اختيار جهة يجب استخدام حساب الذمم {expectedCode}؛ العمليات المباشرة ستُربط بالفواتير");
			}

			if (ModelState.IsValid && money != null && counter != null)
			{
				var userId = _users.GetUserId(User)!;

				// عزل عمليات الحفظ في معاملة واحدة؛ إما السند والقيد معاً أو لا شيء.

				await using var tx =
					await _db.Database.BeginTransactionAsync(
						IsolationLevel.ReadCommitted);

				await FinancialLockService.LockBarnAsync(
					_db,
					barnId.Value);


				var existing = await _db.CashVouchers.AsNoTracking()
					.FirstOrDefaultAsync(v => v.IdempotencyKey == model.IdempotencyKey);

				if (existing != null)
				{
					await tx.RollbackAsync();
					if (existing.BarnId == barnId.Value)
						return RedirectToAction(nameof(Details), new { id = existing.Id });
					return Forbid();
				}

				// القبض: من الصندوق إلى الحساب المقابل.
				// الصرف: من الحساب المقابل إلى الصندوق.
				bool receipt = model.Type == "Receipt";

				// سند الصرف يخفض رصيد الصندوق/البنك؛ افحص قبل الترحيل.
				// الفحص يتم داخل المعاملة نفسها، لكنه يحتاج قفلاً موحداً
				// مع التحويلات والقيود اليدوية لضمان سلامة التزامن كلياً.
				if (!receipt)
				{
					decimal balance = await GetAccountBalanceAsync(
						barnId.Value, money.AccountingAccountId);

					if (balance < model.Amount)
					{
						await tx.RollbackAsync();
						ModelState.AddModelError(nameof(model.Amount),
							$"الرصيد الدفتري غير كافٍ. المتاح: {balance:N2} ₪، المطلوب: {model.Amount:N2} ₪");
						await LoadOptionsAsync(model, barnId.Value);
						return View(model);
					}
				}

				var number = (receipt ? "RC-" : "PY-") +
					DateTime.UtcNow.ToString("yyyyMMdd") + "-" +
					Guid.NewGuid().ToString("N");

				var journal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = model.VoucherDate,
					Description = model.Description.Trim(),
					ReferenceNumber = number,
					Status = "Posted",
					PostedAt = DateTime.UtcNow,
					Lines = new List<JournalEntryLine>
					{
						new()
						{
							AccountingAccountId = money.AccountingAccountId,
							Debit = receipt ? model.Amount : 0m,
							Credit = receipt ? 0m : model.Amount
						},
						new()
						{
							AccountingAccountId = counter.Id,
							Debit = receipt ? 0m : model.Amount,
							Credit = receipt ? model.Amount : 0m
						}
					}
				};

				_db.JournalEntries.Add(journal);
				await _db.SaveChangesAsync();

				var voucher = new CashVoucher
				{
					BarnId = barnId.Value,
					VoucherNumber = number,
					Type = model.Type,
					VoucherDate = model.VoucherDate,
					MoneyAccountId = money.Id,
					CounterAccountingAccountId = counter.Id,
					PartyId = party?.Id,
					Amount = model.Amount,
					Description = model.Description.Trim(),
					ExternalReference = model.ExternalReference?.Trim(),
					Status = "Posted",
					JournalEntryId = journal.Id,
					IdempotencyKey = model.IdempotencyKey,
					CreatedByUserId = userId
				};

				_db.CashVouchers.Add(voucher);
				await _db.SaveChangesAsync();
				await tx.CommitAsync();

				TempData["Success"] = "تم اعتماد السند وإنشاء القيد اليومي المتوازن";
				return RedirectToAction(nameof(Details), new { id = voucher.Id });
			}
		}

		await LoadOptionsAsync(model, barnId.Value);
		return View(model);
	}

	[HttpGet]
	public async Task<IActionResult> Details(int id)
	{
		var barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		var voucher = await _db.CashVouchers.AsNoTracking()
			.Include(v => v.MoneyAccount)
			.Include(v => v.CounterAccountingAccount)
			.Include(v => v.Party)
			.FirstOrDefaultAsync(v => v.Id == id && v.BarnId == barnId.Value);

		if (voucher == null) return NotFound();
		return View(voucher);
	}

	// عكس السند والحذف يستخدمان نفس المعالجة المحاسبية لضمان عدم تكرار القيود.
	private enum ReverseResult
	{
		Success,
		NotFound,
		AlreadyReversed,
		InvalidJournal,
		InsufficientBalance
	}

	private async Task<(ReverseResult Result, string Message)> ReverseVoucherAsync(
		int id, int barnId, string reason)
	{
		await using var tx = await _db.Database.BeginTransactionAsync(
			IsolationLevel.ReadCommitted);

		// يجب أخذ القفل قبل قراءة حالة السند والرصيد؛ لحماية الطلبات المتزامنة.
		await FinancialLockService.LockBarnAsync(_db, barnId);

		var voucher = await _db.CashVouchers
			.FirstOrDefaultAsync(v => v.Id == id && v.BarnId == barnId);

		if (voucher == null)
			return (ReverseResult.NotFound, "السند غير موجود ضمن هذا البركس.");

		// Invoice-generated vouchers are part of a single posted accounting document.
		// Reversing them separately would leave the invoice posted while its payment is gone.
		bool linkedToInvoice = await _db.Invoices.AsNoTracking()
			.AnyAsync(i => i.BarnId == barnId &&
				(i.CashVoucherId == id || i.BankVoucherId == id));
		if (linkedToInvoice)
			return (ReverseResult.InvalidJournal,
				"السند مرتبط بفاتورة؛ لا يمكن عكسه منفرداً. راجع الفاتورة والتسويات من قسم الفواتير.");

		// السند المرتبط بشيك مودع أو محصل يُعكس فقط من إجراء إرجاع الشيك،
		// حتى لا يبقى الشيك نشطاً مع سند معكوس.
		bool linkedToActiveCheque = await _db.Cheques.AsNoTracking()
			.AnyAsync(c => c.BarnId == barnId && !c.IsDeleted &&
				((c.LinkedCashVoucherId == id &&
				  (c.Status == "Deposited" || c.Status == "Cleared")) ||
				 (c.LinkedPaymentVoucherId == id &&
				  (c.Status == "Pending" || c.Status == "Cleared"))));
		if (linkedToActiveCheque)
			return (ReverseResult.InvalidJournal,
				"السند مرتبط بشيك نشط. عالج حالة الشيك أولاً عبر إجراء إرجاع الشيك المناسب.");

		if (voucher.Status != "Posted" || voucher.ReversalJournalEntryId.HasValue)
			return (ReverseResult.AlreadyReversed,
				"السند معكوس مسبقاً أو غير قابل للإلغاء.");

		var original = await _db.JournalEntries.AsNoTracking()
			.Include(j => j.Lines)
			.FirstOrDefaultAsync(j =>
				j.Id == voucher.JournalEntryId && j.BarnId == barnId);

		if (original == null || original.Status != "Posted" ||
			original.Lines.Count != 2 ||
			original.Lines.Sum(l => l.Debit) <= 0m ||
			original.Lines.Sum(l => l.Debit) != original.Lines.Sum(l => l.Credit))
		{
			return (ReverseResult.InvalidJournal,
				"تعذر إلغاء السند: القيد الأصلي غير صالح للمراجعة الآمنة.");
		}

		// عند عكس سند قبض، سيُخفض رصيد البنك/الصندوق.
		if (voucher.Type == "Receipt")
		{
			var money = await _db.MoneyAccounts.AsNoTracking()
				.FirstOrDefaultAsync(m =>
					m.Id == voucher.MoneyAccountId &&
					m.BarnId == barnId &&
					m.AccountingAccount.BarnId == barnId);

			if (money == null)
				return (ReverseResult.InvalidJournal,
					"الحساب النقدي أو البنكي المرتبط بالسند غير موجود.");

			decimal balance = await GetAccountBalanceAsync(barnId, money.AccountingAccountId);
			if (balance < voucher.Amount)
			{
				return (ReverseResult.InsufficientBalance,
					$"لا يمكن إلغاء سند القبض؛ الرصيد المتاح {balance:N2} ₪ " +
					$"أقل من قيمة السند {voucher.Amount:N2} ₪.");
			}
		}

		string description = $"عكس سند {voucher.VoucherNumber}: {reason}";
		if (description.Length > 500)
			description = description[..500];

		string reference = "REV-" + voucher.VoucherNumber;
		if (reference.Length > 100)
			reference = reference[..100];

		var reversal = new JournalEntry
		{
			BarnId = barnId,
			EntryDate = DateOnly.FromDateTime(DateTime.Today),
			ReferenceNumber = reference,
			Description = description,
			Status = "Posted",
			PostedAt = DateTime.UtcNow,
			Lines = original.Lines.Select(l => new JournalEntryLine
			{
				AccountingAccountId = l.AccountingAccountId,
				Debit = l.Credit,
				Credit = l.Debit
			}).ToList()
		};

		_db.JournalEntries.Add(reversal);
		await _db.SaveChangesAsync();

		voucher.Status = "Reversed";
		voucher.ReversalReason = reason;
		voucher.ReversalJournalEntryId = reversal.Id;
		voucher.ReversedAtUtc = DateTime.UtcNow;

		await _db.SaveChangesAsync();
		await tx.CommitAsync();

		return (ReverseResult.Success, "تم إلغاء السند وعكس أثره المالي بنجاح.");
	}

	// زر العكس الموجود مسبقاً في صفحة التفاصيل يبقى يعمل.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Reverse(CashVoucherReverseViewModel model)
	{
		int? barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.Reason) ||
			model.Reason.Trim().Length < 5)
		{
			TempData["Error"] = "اكتب سبباً واضحاً للعكس (5 أحرف على الأقل).";
			return RedirectToAction(nameof(Details), new { id = model.Id });
		}

		var result = await ReverseVoucherAsync(model.Id, barnId.Value, model.Reason.Trim());
		if (result.Result == ReverseResult.NotFound) return NotFound();

		TempData[result.Result == ReverseResult.Success ? "Success" : "Error"] = result.Message;
		return RedirectToAction(nameof(Details), new { id = model.Id });
	}

	// حذف من السجل العادي: عكس مالي موثق وليس مسح السند من قاعدة البيانات.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		int? barnId = await CurrentBarnIdAsync();
		if (barnId == null) return Forbid();

		string? userId = _users.GetUserId(User);
		if (string.IsNullOrWhiteSpace(userId)) return Forbid();

		string reason = $"حذف بواسطة الموظف {userId} بعد تأكيد المستخدم";
		var result = await ReverseVoucherAsync(id, barnId.Value, reason);
		if (result.Result == ReverseResult.NotFound) return NotFound();

		TempData[result.Result == ReverseResult.Success ? "Success" : "Error"] =
			result.Result == ReverseResult.Success
				? "تم حذف السند من السجل وعكس أثره المالي مع الاحتفاظ بسجل المراجعة."
				: result.Message;

		return RedirectToAction(nameof(Index));
	}
}
