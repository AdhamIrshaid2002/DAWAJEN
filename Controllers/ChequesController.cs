using System;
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
public class ChequesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public ChequesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
	{
		_db = db;
		_users = users;
	}

	private async Task<int?> GetBarnIdAsync()
	{
		var userId = _users.GetUserId(User);
		if (string.IsNullOrWhiteSpace(userId)) return null;

		return await _db.BarnAssignments.AsNoTracking()
			.Where(x => x.UserId == userId && x.Barn.IsActive)
			.Select(x => (int?)x.BarnId)
			.SingleOrDefaultAsync();
	}

	private async Task LoadPartiesAsync(ChequeCreateViewModel model, int barnId)
	{
		model.Parties = await _db.Parties.AsNoTracking()
			.Where(x => x.BarnId == barnId && x.IsActive && !x.IsDeleted &&
						(model.Direction == "Received" ? x.IsCustomer : x.IsSupplier))
			.OrderBy(x => x.Name)
			.Select(x => new SelectListItem { Value = x.Id.ToString(), Text = x.Name })
			.ToListAsync();
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		var cheques = await _db.Cheques.AsNoTracking()
			.Include(x => x.Party)
			.Where(x => x.BarnId == barnId.Value && !x.IsDeleted)
			.OrderBy(x => x.DueDate).ThenBy(x => x.Id)
			.ToListAsync();

		return View(cheques);
	}

	[HttpGet]
	public async Task<IActionResult> Create(string direction = "Received")
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();
		if (direction is not ("Received" or "Issued")) return BadRequest();

		var model = new ChequeCreateViewModel { Direction = direction };
		await LoadPartiesAsync(model, barnId.Value);
		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(ChequeCreateViewModel model)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();
		if (model.Direction is not ("Received" or "Issued")) return BadRequest();

		if (string.IsNullOrWhiteSpace(model.ChequeNumber))
			ModelState.AddModelError(nameof(model.ChequeNumber), "رقم الشيك مطلوب.");
		if (string.IsNullOrWhiteSpace(model.BankName))
			ModelState.AddModelError(nameof(model.BankName), "اسم البنك مطلوب.");

		if (model.PartyId.HasValue)
		{
			bool validParty = await _db.Parties.AsNoTracking()
				.AnyAsync(x => x.Id == model.PartyId.Value &&
							   x.BarnId == barnId.Value && x.IsActive && !x.IsDeleted &&
							   (model.Direction == "Received" ? x.IsCustomer : x.IsSupplier));
			if (!validParty)
				ModelState.AddModelError(nameof(model.PartyId), "العميل أو المورد غير صالح لهذا البركس.");
		}

		if (!ModelState.IsValid)
		{
			await LoadPartiesAsync(model, barnId.Value);
			return View(model);
		}

		// Prevent a straightforward duplicate within the barn. A unique database index is
		// recommended separately if hard concurrency-safe duplicate prevention is required.
		var number = model.ChequeNumber.Trim();
		var bankName = model.BankName.Trim();
		bool duplicate = await _db.Cheques.AsNoTracking().AnyAsync(x =>
			x.BarnId == barnId.Value && !x.IsDeleted &&
			x.Direction == model.Direction &&
			x.ChequeNumber == number && x.BankName == bankName);

		if (duplicate)
		{
			ModelState.AddModelError(nameof(model.ChequeNumber),
				"يوجد شيك مسجل بنفس الرقم والبنك والنوع لهذا البركس.");
			await LoadPartiesAsync(model, barnId.Value);
			return View(model);
		}

		var cheque = new Cheque
		{
			BarnId = barnId.Value,
			Direction = model.Direction,
			ChequeNumber = number,
			BankName = bankName,
			IssueDate = model.IssueDate,
			DueDate = model.DueDate,
			Amount = model.Amount,
			Currency = "ILS",
			PartyId = model.PartyId,
			Notes = model.Notes?.Trim(),
			Status = "Pending",
			CreatedByUserId = userId,
			CreatedAtUtc = DateTime.UtcNow
		};

		_db.Cheques.Add(cheque);
		await _db.SaveChangesAsync();
		TempData["Success"] = "تم تسجيل الشيك بنجاح، وهو الآن قيد المتابعة.";
		return RedirectToAction(nameof(Details), new { id = cheque.Id });
	}

	[HttpGet]
	public async Task<IActionResult> Details(int id)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		var cheque = await _db.Cheques.AsNoTracking()
			.Include(x => x.Party)
			.Include(x => x.MoneyAccount)
			.FirstOrDefaultAsync(x => x.Id == id &&
									  x.BarnId == barnId.Value && !x.IsDeleted);
		if (cheque == null) return NotFound();

		ViewBag.BankAccounts = await _db.MoneyAccounts.AsNoTracking()
			.Where(x => x.BarnId == barnId.Value && x.IsActive && x.Kind == "Bank" &&
						x.AccountingAccount.BarnId == barnId.Value &&
						x.AccountingAccount.IsActive && x.AccountingAccount.IsPosting)
			.OrderBy(x => x.Name)
			.Select(x => new SelectListItem { Value = x.Id.ToString(), Text = x.Name })
			.ToListAsync();

		ViewBag.ReceiptOptions = new System.Collections.Generic.List<SelectListItem>();
		if (cheque.Direction == "Received" && cheque.Status == "Deposited" &&
			cheque.MoneyAccountId.HasValue && !cheque.LinkedCashVoucherId.HasValue)
		{
			var candidates = await _db.CashVouchers.AsNoTracking()
				.Where(v => v.BarnId == barnId.Value &&
							v.Type == "Receipt" && v.Status == "Posted" &&
							v.ReversalJournalEntryId == null &&
							v.MoneyAccountId == cheque.MoneyAccountId.Value &&
							v.Amount == cheque.Amount && v.PartyId == cheque.PartyId &&
							_db.JournalEntries.Any(j => j.Id == v.JournalEntryId &&
								j.BarnId == barnId.Value && j.Status == "Posted") &&
							!_db.Cheques.Any(c => c.LinkedCashVoucherId == v.Id))
				.OrderByDescending(v => v.VoucherDate).ThenByDescending(v => v.Id)
				.Take(100)
				.Select(v => new SelectListItem
				{
					Value = v.Id.ToString(),
					Text = v.VoucherNumber + " | " + v.Amount + " ₪ | " + v.VoucherDate
				})
				.ToListAsync();
			ViewBag.ReceiptOptions = candidates;
		}

		ViewBag.PaymentOptions = new System.Collections.Generic.List<SelectListItem>();
		if (cheque.Direction == "Issued" && cheque.Status == "Pending" &&
			!cheque.LinkedPaymentVoucherId.HasValue && cheque.PartyId.HasValue)
		{
			ViewBag.PaymentOptions = await _db.CashVouchers.AsNoTracking()
				.Where(v => v.BarnId == barnId.Value && v.Type == "Payment" &&
					v.Status == "Posted" && v.ReversalJournalEntryId == null &&
					v.PartyId == cheque.PartyId && v.Amount == cheque.Amount &&
					v.CounterAccountingAccount.Code == "2110" &&
					v.MoneyAccount.Kind == "Bank" &&
					!_db.Cheques.Any(c => c.LinkedPaymentVoucherId == v.Id))
				.OrderByDescending(v => v.Id).Take(100)
				.Select(v => new SelectListItem
				{
					Value = v.Id.ToString(),
					Text = v.VoucherNumber + " | " + v.Amount + " ₪ | " + v.MoneyAccount.Name
				}).ToListAsync();
		}

		return View(cheque);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Deposit(int id, int moneyAccountId)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		bool validBank = await _db.MoneyAccounts.AsNoTracking()
			.AnyAsync(x => x.Id == moneyAccountId && x.BarnId == barnId.Value &&
						   x.Kind == "Bank" && x.IsActive &&
						   x.AccountingAccount.BarnId == barnId.Value &&
						   x.AccountingAccount.IsActive && x.AccountingAccount.IsPosting);
		if (!validBank)
		{
			TempData["Error"] = "الحساب البنكي غير صالح أو لا يتبع هذا البركس.";
			return RedirectToAction(nameof(Details), new { id });
		}

		int updated = await _db.Cheques
			.Where(x => x.Id == id && x.BarnId == barnId.Value && !x.IsDeleted &&
						x.Direction == "Received" && x.Status == "Pending")
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(x => x.Status, "Deposited")
				.SetProperty(x => x.MoneyAccountId, moneyAccountId)
				.SetProperty(x => x.DepositedAtUtc, DateTime.UtcNow));

		TempData[updated == 1 ? "Success" : "Error"] = updated == 1
			? "تم تسجيل إيداع الشيك، وهو بانتظار تأكيد التحصيل من البنك."
			: "لا يمكن إيداع هذا الشيك. قد تكون حالته تغيرت مسبقاً.";
		return RedirectToAction(nameof(Details), new { id });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> LinkReceipt(int id, int voucherId)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var cheque = await _db.Cheques.FirstOrDefaultAsync(x =>
				x.Id == id && x.BarnId == barnId.Value && !x.IsDeleted);
			if (cheque == null) return NotFound();

			if (cheque.Direction != "Received" || cheque.Status != "Deposited" ||
				!cheque.MoneyAccountId.HasValue || cheque.LinkedCashVoucherId.HasValue)
			{
				TempData["Error"] = "الشيك غير قابل للربط أو مرتبط بسند مسبقاً.";
				return RedirectToAction(nameof(Details), new { id });
			}

			var voucher = await _db.CashVouchers.AsNoTracking()
				.FirstOrDefaultAsync(v => v.Id == voucherId && v.BarnId == barnId.Value &&
										  v.Type == "Receipt" && v.Status == "Posted" &&
										  v.ReversalJournalEntryId == null &&
										  v.MoneyAccountId == cheque.MoneyAccountId.Value &&
										  v.Amount == cheque.Amount &&
										  v.PartyId == cheque.PartyId &&
										  _db.JournalEntries.Any(j => j.Id == v.JournalEntryId &&
											  j.BarnId == barnId.Value && j.Status == "Posted"));

			if (voucher == null)
			{
				TempData["Error"] = "السند غير مطابق للشيك في الحساب أو المبلغ أو الجهة، أو غير مرحّل.";
				return RedirectToAction(nameof(Details), new { id });
			}

			bool alreadyLinked = await _db.Cheques.AsNoTracking()
				.AnyAsync(c => c.LinkedCashVoucherId == voucher.Id);
			if (alreadyLinked)
			{
				TempData["Error"] = "سند القبض مرتبط بشيك آخر مسبقاً.";
				return RedirectToAction(nameof(Details), new { id });
			}

			cheque.LinkedCashVoucherId = voucher.Id;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();

			TempData["Success"] = "تم ربط الشيك بسند القبض دون إنشاء أي حركة مالية إضافية.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر الربط بسبب تعارض في البيانات أو وجود ربط سابق.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر إتمام الربط المالي. يرجى المحاولة مرة أخرى.";
		}

		return RedirectToAction(nameof(Details), new { id });
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();

		int updated = await _db.Cheques
			.Where(c => c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted &&
						c.Status == "Pending" && c.LinkedCashVoucherId == null &&
						c.LinkedPaymentVoucherId == null &&
						c.RecognitionJournalEntryId == null &&
						c.SettlementJournalEntryId == null && c.ReturnJournalEntryId == null)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(c => c.IsDeleted, true)
				.SetProperty(c => c.DeletedAtUtc, DateTime.UtcNow)
				.SetProperty(c => c.DeletedByUserId, userId));

		TempData[updated == 1 ? "Success" : "Error"] = updated == 1
			? "تم حذف الشيك من السجل بنجاح."
			: "لا يمكن حذف الشيك؛ الحذف متاح للشيكات المعلقة غير المرتبطة بحركات مالية فقط.";
		return RedirectToAction(nameof(Index));
	}

	// الرصيد الدفتري يُحسب من جميع القيود المرحلة، بما فيها القيود العكسية.
	private async Task<decimal> GetMoneyLedgerBalanceAsync(int barnId, int ledgerAccountId)
	{
		return await _db.JournalEntries.AsNoTracking()
			.Where(j => j.BarnId == barnId && j.Status == "Posted")
			.SelectMany(j => j.Lines)
			.Where(l => l.AccountingAccountId == ledgerAccountId)
			.SumAsync(l => (decimal?)(l.Debit - l.Credit)) ?? 0m;
	}

	// Clear: يستدعى فقط بعد تأكيد البنك للتحصيل الفعلي.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Clear(int id, bool confirmBankCleared, bool confirmNoExistingReceipt)
	{
		int? barnId = await GetBarnIdAsync();
		string? userId = _users.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();

		if (!confirmBankCleared)
		{
			TempData["Error"] = "يجب تأكيد التحصيل الفعلي من البنك قبل التنفيذ.";
			return RedirectToAction(nameof(Details), new { id });
		}

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var cheque = await _db.Cheques.FirstOrDefaultAsync(c =>
				c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted);
			if (cheque == null) return NotFound();

			if (cheque.Direction != "Received" || cheque.Status != "Deposited" ||
				!cheque.MoneyAccountId.HasValue || cheque.SettlementJournalEntryId.HasValue ||
				cheque.ReturnJournalEntryId.HasValue ||
				cheque.RecognitionJournalEntryId.HasValue ||
				cheque.Amount <= 0m || decimal.Round(cheque.Amount, 2) != cheque.Amount)
			{
				TempData["Error"] = "الشيك غير مؤهل للتحصيل، أو تمت معالجته مسبقاً.";
				return RedirectToAction(nameof(Details), new { id });
			}

			var money = await _db.MoneyAccounts.AsNoTracking()
				.Include(m => m.AccountingAccount)
				.FirstOrDefaultAsync(m => m.Id == cheque.MoneyAccountId.Value &&
					m.BarnId == barnId.Value && m.Kind == "Bank" && m.IsActive &&
					m.AccountingAccount.BarnId == barnId.Value &&
					m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting);
			if (money == null)
			{
				TempData["Error"] = "الحساب البنكي غير صالح للتحصيل.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (cheque.LinkedCashVoucherId.HasValue)
			{
				// السند المرحّل سبق أن رفع رصيد البنك: لا ننشئ قيداً أو سنداً جديداً.
				var voucher = await _db.CashVouchers.AsNoTracking()
					.FirstOrDefaultAsync(v => v.Id == cheque.LinkedCashVoucherId.Value &&
						v.BarnId == barnId.Value && v.Type == "Receipt" &&
						v.Status == "Posted" && v.ReversalJournalEntryId == null &&
						v.MoneyAccountId == money.Id && v.Amount == cheque.Amount &&
						v.PartyId == cheque.PartyId);

				bool posted = voucher != null && await _db.JournalEntries.AsNoTracking()
					.AnyAsync(j => j.Id == voucher.JournalEntryId &&
						j.BarnId == barnId.Value && j.Status == "Posted");

				if (!posted || voucher == null)
				{
					TempData["Error"] = "السند المرتبط غير صالح أو عُكس سابقاً؛ راجع السند قبل التحصيل.";
					return RedirectToAction(nameof(Details), new { id });
				}

				cheque.SettlementJournalEntryId = voucher.JournalEntryId;
			}
			else
			{
				// عند غياب السند: التحصيل يتم كسند قبض ذمم عميل واحد فقط.
				// لا نختار حساباً مقابلاً افتراضياً إذا لم يوجد عميل.
				if (!cheque.PartyId.HasValue || !confirmNoExistingReceipt)
				{
					TempData["Error"] = "يجب اختيار عميل عند تسجيل الشيك، وتأكيد عدم وجود سند قبض سابق.";
					return RedirectToAction(nameof(Details), new { id });
				}

				bool validCustomer = await _db.Parties.AsNoTracking().AnyAsync(p =>
					p.Id == cheque.PartyId.Value && p.BarnId == barnId.Value && p.IsCustomer);
				if (!validCustomer)
				{
					TempData["Error"] = "عميل الشيك غير صالح لهذا البركس.";
					return RedirectToAction(nameof(Details), new { id });
				}

				// منع تسجيل سند قبض ثانٍ مطابق إذا كان الأول موجوداً ولكنه غير مرتبط.
				bool matchingPostedReceipt = await _db.CashVouchers.AsNoTracking().AnyAsync(v =>
					v.BarnId == barnId.Value && v.Type == "Receipt" &&
					v.Status == "Posted" && v.ReversalJournalEntryId == null &&
					v.MoneyAccountId == money.Id && v.Amount == cheque.Amount &&
					v.PartyId == cheque.PartyId);
				if (matchingPostedReceipt)
				{
					TempData["Error"] = "يوجد سند قبض مطابق مسبقاً. اربطه بالشيك بدلاً من إنشاء سند ثانٍ.";
					return RedirectToAction(nameof(Details), new { id });
				}

				var receivable = await _db.AccountingAccounts.AsNoTracking()
					.FirstOrDefaultAsync(a => a.BarnId == barnId.Value &&
						a.Code == "1140" && a.IsActive && a.IsPosting &&
						a.AccountType == "Asset");
				if (receivable == null || receivable.Id == money.AccountingAccountId)
				{
					TempData["Error"] = "حساب ذمم العملاء 1140 غير موجود أو غير صالح؛ لا يمكن التحصيل تلقائياً.";
					return RedirectToAction(nameof(Details), new { id });
				}

				var number = "RC-CHQ-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" +
							 Guid.NewGuid().ToString("N");
				var description = $"تحصيل فعلي للشيك {cheque.ChequeNumber} من البنك";
				var journal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = DateOnly.FromDateTime(DateTime.Today),
					Description = description,
					ReferenceNumber = number,
					Status = "Posted",
					PostedAt = DateTime.UtcNow,
					Lines = new System.Collections.Generic.List<JournalEntryLine>
					{
						new() { AccountingAccountId = money.AccountingAccountId, Debit = cheque.Amount, Credit = 0m },
						new() { AccountingAccountId = receivable.Id, Debit = 0m, Credit = cheque.Amount }
					}
				};
				_db.JournalEntries.Add(journal);
				await _db.SaveChangesAsync();

				var voucher = new CashVoucher
				{
					BarnId = barnId.Value,
					VoucherNumber = number,
					VoucherDate = DateOnly.FromDateTime(DateTime.Today),
					Type = "Receipt",
					MoneyAccountId = money.Id,
					CounterAccountingAccountId = receivable.Id,
					PartyId = cheque.PartyId,
					Amount = cheque.Amount,
					Description = description,
					ExternalReference = cheque.ChequeNumber,
					Status = "Posted",
					JournalEntryId = journal.Id,
					IdempotencyKey = Guid.NewGuid(),
					CreatedByUserId = userId,
					CreatedAtUtc = DateTime.UtcNow
				};
				_db.CashVouchers.Add(voucher);
				await _db.SaveChangesAsync();

				cheque.LinkedCashVoucherId = voucher.Id;
				cheque.SettlementJournalEntryId = journal.Id;
			}

			cheque.Status = "Cleared";
			cheque.SettledAtUtc = DateTime.UtcNow;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();

			TempData["Success"] = "تم تأكيد تحصيل الشيك دون تكرار الأثر المحاسبي.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر حفظ التحصيل بسبب تعارض في بيانات السند أو القيد.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر تنفيذ العملية المالية أو الحصول على القفل.";
		}

		return RedirectToAction(nameof(Details), new { id });
	}

	// Return: إذا لم يُرحّل شيك إلى البنك فلا نُنشئ عكساً وهمياً.
	// إذا كان هناك سند قبض مرحّل، يُعكس بالكامل داخل نفس المعاملة.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Return(int id, string reason)
	{
		int? barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();
		reason = reason?.Trim() ?? string.Empty;
		if (reason.Length < 5 || reason.Length > 400)
		{
			TempData["Error"] = "اكتب سبب الإرجاع (من 5 إلى 400 حرف).";
			return RedirectToAction(nameof(Details), new { id });
		}

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var cheque = await _db.Cheques.FirstOrDefaultAsync(c =>
				c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted);
			if (cheque == null) return NotFound();

			if (cheque.Direction != "Received" ||
				(cheque.Status != "Deposited" && cheque.Status != "Cleared") ||
				cheque.ReturnJournalEntryId.HasValue ||
				cheque.RecognitionJournalEntryId.HasValue)
			{
				TempData["Error"] = "الشيك غير قابل للإرجاع أو سبق إرجاعه.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (cheque.LinkedCashVoucherId.HasValue)
			{
				var voucher = await _db.CashVouchers.FirstOrDefaultAsync(v =>
					v.Id == cheque.LinkedCashVoucherId.Value &&
					v.BarnId == barnId.Value && v.Type == "Receipt" &&
					v.Status == "Posted" && v.ReversalJournalEntryId == null &&
					v.Amount == cheque.Amount && v.PartyId == cheque.PartyId &&
					v.MoneyAccountId == cheque.MoneyAccountId);
				if (voucher == null)
				{
					TempData["Error"] = "سند القبض المرتبط غير صالح أو معكوس مسبقاً؛ راجع السند.";
					return RedirectToAction(nameof(Details), new { id });
				}

				var original = await _db.JournalEntries.AsNoTracking()
					.Include(j => j.Lines)
					.FirstOrDefaultAsync(j => j.Id == voucher.JournalEntryId &&
						j.BarnId == barnId.Value && j.Status == "Posted");
				if (original == null || original.Lines.Count < 2 ||
					original.Lines.Sum(l => l.Debit) <= 0 ||
					original.Lines.Sum(l => l.Debit) != original.Lines.Sum(l => l.Credit))
				{
					TempData["Error"] = "القيد الأصلي للسند غير صالح للعكس الآمن.";
					return RedirectToAction(nameof(Details), new { id });
				}

				var moneyLedgerIds = await _db.MoneyAccounts.AsNoTracking()
					.Where(m => m.BarnId == barnId.Value)
					.Select(m => m.AccountingAccountId).Distinct().ToListAsync();
				var withdrawals = original.Lines
					.Where(l => moneyLedgerIds.Contains(l.AccountingAccountId))
					.GroupBy(l => l.AccountingAccountId)
					.Select(g => new { LedgerId = g.Key, Change = g.Sum(l => l.Credit - l.Debit) })
					.Where(g => g.Change < 0).ToList();

				foreach (var withdrawal in withdrawals)
				{
					decimal balance = await GetMoneyLedgerBalanceAsync(barnId.Value, withdrawal.LedgerId);
					if (balance + withdrawal.Change < 0m)
					{
						TempData["Error"] = $"لا يمكن عكس السند: الرصيد في الحساب {withdrawal.LedgerId} غير كافٍ.";
						return RedirectToAction(nameof(Details), new { id });
					}
				}

				string desc = $"إرجاع شيك {cheque.ChequeNumber}، عكس سند {voucher.VoucherNumber}: {reason}";
				if (desc.Length > 500) desc = desc[..500];
				string reference = "CHQ-RET-" + cheque.Id + "-" + Guid.NewGuid().ToString("N")[..12];
				var reversal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = DateOnly.FromDateTime(DateTime.Today),
					ReferenceNumber = reference,
					Description = desc,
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
				voucher.ReversalJournalEntryId = reversal.Id;
				voucher.ReversedAtUtc = DateTime.UtcNow;
				voucher.ReversalReason = $"إرجاع الشيك {cheque.ChequeNumber}: {reason}";
				if (voucher.ReversalReason.Length > 500)
					voucher.ReversalReason = voucher.ReversalReason[..500];
				cheque.ReturnJournalEntryId = reversal.Id;
			}
			else if (cheque.Status == "Cleared" || cheque.SettlementJournalEntryId.HasValue)
			{
				TempData["Error"] = "هذا الشيك محسّب مالياً دون سند مرتبط، ويلزم تدقيقه قبل الإرجاع.";
				return RedirectToAction(nameof(Details), new { id });
			}

			cheque.Status = "Returned";
			cheque.ReturnedAtUtc = DateTime.UtcNow;
			cheque.ReturnReason = reason;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = cheque.ReturnJournalEntryId.HasValue
				? "تم تسجيل إرجاع الشيك وعكس سند القبض المرتبط بأمان."
				: "تم تسجيل إرجاع الشيك؛ لم يكن له أثر مالي يلزم عكسه.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر تسجيل إرجاع الشيك بسبب تعارض في البيانات.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر تنفيذ العملية المالية أو الحصول على القفل.";
		}

		return RedirectToAction(nameof(Details), new { id });
	}



	// الشيك الصادر يمكن ربطه بسند صرف قائم دون إجراء قيد جديد.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> LinkPayment(int id, int voucherId)
	{
		int? barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();
		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var cheque = await _db.Cheques.FirstOrDefaultAsync(c =>
				c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted);
			if (cheque == null) return NotFound();
			if (cheque.Direction != "Issued" || cheque.Status != "Pending" ||
				cheque.LinkedPaymentVoucherId.HasValue || cheque.LinkedCashVoucherId.HasValue ||
				cheque.SettlementJournalEntryId.HasValue || cheque.ReturnJournalEntryId.HasValue)
			{
				TempData["Error"] = "الشيك غير قابل للربط بسند صرف.";
				return RedirectToAction(nameof(Details), new { id });
			}

			var voucher = await _db.CashVouchers.AsNoTracking()
				.FirstOrDefaultAsync(v => v.Id == voucherId && v.BarnId == barnId.Value &&
					v.Type == "Payment" && v.Status == "Posted" &&
					v.ReversalJournalEntryId == null && v.Amount == cheque.Amount &&
					v.PartyId == cheque.PartyId && v.CounterAccountingAccount.Code == "2110" &&
					v.MoneyAccount.BarnId == barnId.Value && v.MoneyAccount.Kind == "Bank");
			if (voucher == null || !cheque.PartyId.HasValue)
			{
				TempData["Error"] = "سند الصرف لا يطابق المورد أو المبلغ أو الحساب المطلوب.";
				return RedirectToAction(nameof(Details), new { id });
			}

			bool journalPosted = await _db.JournalEntries.AsNoTracking().AnyAsync(j =>
				j.Id == voucher.JournalEntryId && j.BarnId == barnId.Value && j.Status == "Posted");
			bool inUse = await _db.Cheques.AsNoTracking().AnyAsync(c => c.LinkedPaymentVoucherId == voucher.Id);
			if (!journalPosted || inUse)
			{
				TempData["Error"] = "سند الصرف غير مرحّل أو مرتبط بشيك آخر.";
				return RedirectToAction(nameof(Details), new { id });
			}

			cheque.LinkedPaymentVoucherId = voucher.Id;
			cheque.MoneyAccountId = voucher.MoneyAccountId;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = "تم ربط الشيك بسند الصرف الموجود، دون قيد مالي إضافي.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر ربط سند الصرف؛ راجع ارتباطات السند.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر تنفيذ عملية الربط حالياً.";
		}
		return RedirectToAction(nameof(Details), new { id });
	}

	// تأكيد أن البنك صرف الشيك الصادر بالفعل، وليس مجرد تسليمه للمورد.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> SettleIssued(
		int id, int moneyAccountId, bool confirmBankPaid, bool confirmNoExistingPayment)
	{
		int? barnId = await GetBarnIdAsync();
		string? userId = _users.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();
		if (!confirmBankPaid)
		{
			TempData["Error"] = "يجب تأكيد صرف قيمة الشيك فعلياً من البنك.";
			return RedirectToAction(nameof(Details), new { id });
		}
		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var cheque = await _db.Cheques.FirstOrDefaultAsync(c =>
				c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted);
			if (cheque == null) return NotFound();
			if (cheque.Direction != "Issued" || cheque.Status != "Pending" ||
				cheque.SettlementJournalEntryId.HasValue || cheque.ReturnJournalEntryId.HasValue ||
				cheque.RecognitionJournalEntryId.HasValue ||
				!cheque.PartyId.HasValue || cheque.Amount <= 0 ||
				decimal.Round(cheque.Amount, 2) != cheque.Amount)
			{
				TempData["Error"] = "الشيك غير مؤهل للصرف أو تمت تسويته سابقاً.";
				return RedirectToAction(nameof(Details), new { id });
			}
			bool supplierValid = await _db.Parties.AsNoTracking().AnyAsync(p =>
				p.Id == cheque.PartyId.Value && p.BarnId == barnId.Value && p.IsSupplier);
			if (!supplierValid)
			{
				TempData["Error"] = "المورد غير صالح ضمن البركس الحالي.";
				return RedirectToAction(nameof(Details), new { id });
			}
			var bank = await _db.MoneyAccounts.AsNoTracking().Include(m => m.AccountingAccount)
				.FirstOrDefaultAsync(m => m.Id == moneyAccountId && m.BarnId == barnId.Value &&
					m.Kind == "Bank" && m.IsActive && m.AccountingAccount.BarnId == barnId.Value &&
					m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting);
			if (bank == null)
			{
				TempData["Error"] = "الحساب البنكي المحدد غير صالح.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (cheque.LinkedPaymentVoucherId.HasValue)
			{
				var voucher = await _db.CashVouchers.AsNoTracking().FirstOrDefaultAsync(v =>
					v.Id == cheque.LinkedPaymentVoucherId.Value && v.BarnId == barnId.Value &&
					v.Type == "Payment" && v.Status == "Posted" &&
					v.ReversalJournalEntryId == null && v.MoneyAccountId == bank.Id &&
					v.Amount == cheque.Amount && v.PartyId == cheque.PartyId &&
					v.CounterAccountingAccount.Code == "2110");
				if (voucher == null || !await _db.JournalEntries.AsNoTracking().AnyAsync(j =>
					j.Id == voucher.JournalEntryId && j.BarnId == barnId.Value && j.Status == "Posted"))
				{
					TempData["Error"] = "سند الصرف المرتبط غير صالح أو تم عكسه.";
					return RedirectToAction(nameof(Details), new { id });
				}
				// سند الصرف السابق سبق أن خفض البنك؛ لا نكرر القيد.
				cheque.SettlementJournalEntryId = voucher.JournalEntryId;
			}
			else
			{
				if (!confirmNoExistingPayment)
				{
					TempData["Error"] = "أكد عدم وجود سند صرف سبق تسجيله لنفس العملية.";
					return RedirectToAction(nameof(Details), new { id });
				}
				bool existing = await _db.CashVouchers.AsNoTracking().AnyAsync(v =>
					v.BarnId == barnId.Value && v.Type == "Payment" && v.Status == "Posted" &&
					v.ReversalJournalEntryId == null && v.MoneyAccountId == bank.Id &&
					v.Amount == cheque.Amount && v.PartyId == cheque.PartyId);
				if (existing)
				{
					TempData["Error"] = "يوجد سند صرف مطابق؛ اربطه أولاً بدلاً من خصم البنك مرتين.";
					return RedirectToAction(nameof(Details), new { id });
				}
				var payable = await _db.AccountingAccounts.AsNoTracking().FirstOrDefaultAsync(a =>
					a.BarnId == barnId.Value && a.Code == "2110" && a.AccountType == "Liability" &&
					a.IsActive && a.IsPosting);
				if (payable == null || payable.Id == bank.AccountingAccountId)
				{
					TempData["Error"] = "حساب ذمم الموردين 2110 غير متاح؛ لا يمكن ترحيل الصرف.";
					return RedirectToAction(nameof(Details), new { id });
				}
				decimal balance = await GetMoneyLedgerBalanceAsync(barnId.Value, bank.AccountingAccountId);
				if (balance < cheque.Amount)
				{
					TempData["Error"] = $"الرصيد البنكي غير كافٍ. المتاح: {balance:N2} ₪.";
					return RedirectToAction(nameof(Details), new { id });
				}
				string number = "PY-CHQ-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" +
					Guid.NewGuid().ToString("N");
				string description = $"صرف شيك رقم {cheque.ChequeNumber} للمورد";
				var journal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = DateOnly.FromDateTime(DateTime.Today),
					ReferenceNumber = number,
					Description = description,
					Status = "Posted",
					PostedAt = DateTime.UtcNow,
					Lines = new System.Collections.Generic.List<JournalEntryLine>
					{
						new() { AccountingAccountId = payable.Id, Debit = cheque.Amount, Credit = 0m },
						new() { AccountingAccountId = bank.AccountingAccountId, Debit = 0m, Credit = cheque.Amount }
					}
				};
				_db.JournalEntries.Add(journal);
				await _db.SaveChangesAsync();
				var voucher = new CashVoucher
				{
					BarnId = barnId.Value,
					VoucherNumber = number,
					VoucherDate = DateOnly.FromDateTime(DateTime.Today),
					Type = "Payment",
					MoneyAccountId = bank.Id,
					CounterAccountingAccountId = payable.Id,
					PartyId = cheque.PartyId,
					Amount = cheque.Amount,
					Description = description,
					ExternalReference = cheque.ChequeNumber,
					Status = "Posted",
					JournalEntryId = journal.Id,
					IdempotencyKey = Guid.NewGuid(),
					CreatedByUserId = userId,
					CreatedAtUtc = DateTime.UtcNow
				};
				_db.CashVouchers.Add(voucher);
				await _db.SaveChangesAsync();
				cheque.LinkedPaymentVoucherId = voucher.Id;
				cheque.SettlementJournalEntryId = journal.Id;
			}
			cheque.MoneyAccountId = bank.Id;
			cheque.Status = "Cleared";
			cheque.SettledAtUtc = DateTime.UtcNow;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = "تم تأكيد صرف الشيك دون خصم مزدوج لرصيد البنك.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر اعتماد الصرف بسبب تعارض في البيانات.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر إتمام العملية المالية أو الحصول على القفل.";
		}
		return RedirectToAction(nameof(Details), new { id });
	}

	// إرجاع الشيك الصادر: لا يُعكس قيد إلا إذا كانت هناك حركة مالية مرتبطة به.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> ReturnIssued(int id, string reason, bool confirmBankReversed)
	{
		int? barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();
		reason = reason?.Trim() ?? string.Empty;
		if (reason.Length < 5 || reason.Length > 400)
		{
			TempData["Error"] = "سبب الإرجاع مطلوب من 5 إلى 400 حرف.";
			return RedirectToAction(nameof(Details), new { id });
		}
		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);
			var cheque = await _db.Cheques.FirstOrDefaultAsync(c =>
				c.Id == id && c.BarnId == barnId.Value && !c.IsDeleted);
			if (cheque == null) return NotFound();
			if (cheque.Direction != "Issued" ||
				(cheque.Status != "Pending" && cheque.Status != "Cleared") ||
				cheque.ReturnJournalEntryId.HasValue || cheque.RecognitionJournalEntryId.HasValue)
			{
				TempData["Error"] = "الشيك غير قابل للإرجاع أو تم إرجاعه مسبقاً.";
				return RedirectToAction(nameof(Details), new { id });
			}
			if (cheque.LinkedPaymentVoucherId.HasValue)
			{
				if (!confirmBankReversed)
				{
					TempData["Error"] = "لا يُعكس سند الصرف إلا بعد التأكد من إعادة البنك المبلغ فعلياً.";
					return RedirectToAction(nameof(Details), new { id });
				}
				var voucher = await _db.CashVouchers.FirstOrDefaultAsync(v =>
					v.Id == cheque.LinkedPaymentVoucherId.Value && v.BarnId == barnId.Value &&
					v.Type == "Payment" && v.Status == "Posted" && v.ReversalJournalEntryId == null &&
					v.PartyId == cheque.PartyId && v.Amount == cheque.Amount &&
					v.MoneyAccountId == cheque.MoneyAccountId && v.CounterAccountingAccount.Code == "2110");
				if (voucher == null)
				{
					TempData["Error"] = "سند الصرف المرتبط غير صالح أو معكوس سابقاً.";
					return RedirectToAction(nameof(Details), new { id });
				}
				var original = await _db.JournalEntries.AsNoTracking().Include(j => j.Lines)
					.FirstOrDefaultAsync(j => j.Id == voucher.JournalEntryId &&
						j.BarnId == barnId.Value && j.Status == "Posted");
				if (original == null || original.Lines.Count != 2 ||
					original.Lines.Sum(l => l.Debit) <= 0m ||
					original.Lines.Sum(l => l.Debit) != original.Lines.Sum(l => l.Credit))
				{
					TempData["Error"] = "القيد الأصلي لا يصلح للعكس الآمن.";
					return RedirectToAction(nameof(Details), new { id });
				}
				var reversal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = DateOnly.FromDateTime(DateTime.Today),
					ReferenceNumber = "CHQ-ISS-RET-" + cheque.Id + "-" + Guid.NewGuid().ToString("N")[..12],
					Description = ($"إرجاع الشيك الصادر {cheque.ChequeNumber}: {reason}")[..Math.Min(($"إرجاع الشيك الصادر {cheque.ChequeNumber}: {reason}").Length, 500)],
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
				voucher.ReversalJournalEntryId = reversal.Id;
				voucher.ReversedAtUtc = DateTime.UtcNow;
				voucher.ReversalReason = ("إرجاع شيك صادر: " + reason)[..Math.Min(("إرجاع شيك صادر: " + reason).Length, 500)];
				cheque.ReturnJournalEntryId = reversal.Id;
			}
			else if (cheque.Status == "Cleared" || cheque.SettlementJournalEntryId.HasValue)
			{
				TempData["Error"] = "شيك مصروف دون سند مرتبط؛ يلزم تدقيقه يدوياً قبل إرجاعه.";
				return RedirectToAction(nameof(Details), new { id });
			}
			cheque.Status = "Returned";
			cheque.ReturnReason = reason;
			cheque.ReturnedAtUtc = DateTime.UtcNow;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = cheque.ReturnJournalEntryId.HasValue
				? "تم تسجيل إرجاع الشيك وعكس سند الصرف وفق تأكيد البنك."
				: "تم تسجيل إرجاع الشيك دون إنشاء حركة بنكية غير موجودة.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر تسجيل إرجاع الشيك بسبب تعارض في البيانات.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر إتمام الإرجاع المالي.";
		}
		return RedirectToAction(nameof(Details), new { id });
	}

}
