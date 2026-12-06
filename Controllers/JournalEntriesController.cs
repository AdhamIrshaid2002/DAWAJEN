using System;
using System.Collections.Generic;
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
public class JournalEntriesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public JournalEntriesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
	{
		_db = db;
		_users = users;
	}

	private async Task<int?> GetBarnIdAsync()
	{
		var userId = _users.GetUserId(User);
		if (string.IsNullOrWhiteSpace(userId)) return null;

		return await _db.BarnAssignments.AsNoTracking()
			.Where(a => a.UserId == userId && a.Barn.IsActive)
			.Select(a => (int?)a.BarnId)
			.SingleOrDefaultAsync();
	}

	private async Task LoadAccountsAsync(int barnId)
	{
		ViewBag.AccountOptions = await _db.AccountingAccounts.AsNoTracking()
			.Where(a => a.BarnId == barnId && a.IsPosting && a.IsActive)
			.OrderBy(a => a.Code)
			.Select(a => new SelectListItem { Value = a.Id.ToString(), Text = a.Code + " - " + a.Name })
			.ToListAsync();
	}

	private async Task<decimal> GetAccountBalanceAsync(int barnId, int accountId)
	{
		// لا تستبعد IsDeleted هنا: القيود المُرحّلة المعكوسة تظل جزءاً من دفتر الأستاذ.
		return await _db.JournalEntries.AsNoTracking()
			.Where(j => j.BarnId == barnId && j.Status == "Posted")
			.SelectMany(j => j.Lines)
			.Where(l => l.AccountingAccountId == accountId)
			.SumAsync(l => (decimal?)(l.Debit - l.Credit)) ?? 0m;
	}

	private async Task<bool> IsLinkedToOtherDocumentAsync(int barnId, int journalId)
	{
		// أي قيد مرتبط بمستند تشغيلي يجب إلغاؤه من المستند نفسه.
		return await _db.CashVouchers.AnyAsync(v => v.BarnId == barnId &&
					   (v.JournalEntryId == journalId || v.ReversalJournalEntryId == journalId))
			|| await _db.MoneyTransfers.AnyAsync(t => t.BarnId == barnId &&
					   (t.JournalEntryId == journalId || t.ReversalJournalEntryId == journalId))
			|| await _db.OpeningBalances.AnyAsync(o => o.BarnId == barnId && o.JournalEntryId == journalId)
			// A posted invoice and party opening balance own their journal entries.
			// Never let the manual-journal screen reverse either the original or its reversal.
			|| await _db.Invoices.AnyAsync(i => i.BarnId == barnId &&
				(i.JournalEntryId == journalId || i.ReversalJournalEntryId == journalId))
			|| await _db.PartyOpeningBalances.AnyAsync(o => o.BarnId == barnId &&
				(o.JournalEntryId == journalId || o.ReversalJournalEntryId == journalId))
			|| await _db.Cheques.AnyAsync(c => c.BarnId == barnId &&
					   (c.RecognitionJournalEntryId == journalId ||
						c.SettlementJournalEntryId == journalId ||
						c.ReturnJournalEntryId == journalId));
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		var entries = await _db.JournalEntries.AsNoTracking()
			.Include(e => e.Lines)
			.Where(e => e.BarnId == barnId.Value && !e.IsDeleted)
			.OrderByDescending(e => e.EntryDate)
			.ThenByDescending(e => e.Id)
			.ToListAsync();

		return View(entries);
	}

	[HttpGet]
	public async Task<IActionResult> Create()
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		var model = new JournalEntryCreateViewModel
		{
			Lines = Enumerable.Range(0, 6).Select(_ => new JournalLineInputViewModel()).ToList()
		};
		await LoadAccountsAsync(barnId.Value);
		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(JournalEntryCreateViewModel model)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		model.Lines ??= new();
		if (model.Lines.Count > 30)
			ModelState.AddModelError(string.Empty, "الحد الأقصى 30 سطراً للقيد الواحد");

		var lines = model.Lines
			.Where(x => x.AccountingAccountId != 0 || x.Debit != 0 || x.Credit != 0)
			.ToList();

		if (lines.Count < 2)
			ModelState.AddModelError(string.Empty, "يجب إدخال سطرين محاسبيين على الأقل");

		foreach (var line in lines)
		{
			if (line.AccountingAccountId <= 0)
				ModelState.AddModelError(string.Empty, "اختر حساباً لكل سطر مستخدم");

			if (line.Debit < 0 || line.Credit < 0 ||
				(line.Debit > 0 && line.Credit > 0) ||
				(line.Debit == 0 && line.Credit == 0))
				ModelState.AddModelError(string.Empty, "كل سطر يجب أن يحتوي على مبلغ مدين أو دائن موجب فقط");

			if (decimal.Round(line.Debit, 2) != line.Debit ||
				decimal.Round(line.Credit, 2) != line.Credit ||
				line.Debit > 999999999m || line.Credit > 999999999m)
				ModelState.AddModelError(string.Empty, "المبالغ يجب أن تكون صحيحة وبمنزلتين عشريتين كحد أقصى");
		}

		if (lines.Sum(x => x.Debit) <= 0 || lines.Sum(x => x.Debit) != lines.Sum(x => x.Credit))
			ModelState.AddModelError(string.Empty, "مجموع المدين يجب أن يساوي مجموع الدائن");

		var selectedIds = lines.Select(x => x.AccountingAccountId).Distinct().ToList();
		var validIds = await _db.AccountingAccounts.AsNoTracking()
			.Where(a => a.BarnId == barnId.Value && a.IsActive && a.IsPosting &&
						selectedIds.Contains(a.Id))
			.Select(a => a.Id).ToListAsync();

		if (validIds.Count != selectedIds.Count)
			ModelState.AddModelError(string.Empty, "هناك حساب غير مسموح أو تابع لبركس آخر");

		if (model.EntryDate == default)
			ModelState.AddModelError(nameof(model.EntryDate), "تاريخ القيد مطلوب");

		if (ModelState.IsValid)
		{
			var entry = new JournalEntry
			{
				BarnId = barnId.Value,
				EntryDate = model.EntryDate,
				Description = model.Description.Trim(),
				ReferenceNumber = model.ReferenceNumber?.Trim(),
				Status = "Draft",
				Lines = lines.Select(x => new JournalEntryLine
				{
					AccountingAccountId = x.AccountingAccountId,
					Debit = x.Debit,
					Credit = x.Credit
				}).ToList()
			};
			_db.JournalEntries.Add(entry);
			await _db.SaveChangesAsync();
			TempData["Success"] = "تم حفظ القيد كمسودة. راجعه ثم قم بترحيله.";
			return RedirectToAction(nameof(Details), new { id = entry.Id });
		}

		await LoadAccountsAsync(barnId.Value);
		return View(model);
	}

	[HttpGet]
	public async Task<IActionResult> Details(int id)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		var entry = await _db.JournalEntries.AsNoTracking()
			.Include(e => e.Lines).ThenInclude(l => l.AccountingAccount)
			.FirstOrDefaultAsync(e => e.Id == id && e.BarnId == barnId.Value && !e.IsDeleted);
		if (entry == null) return NotFound();
		return View(entry);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Post(int id)
	{
		var barnId = await GetBarnIdAsync();
		if (barnId == null) return Forbid();

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var entry = await _db.JournalEntries.Include(e => e.Lines)
				.FirstOrDefaultAsync(e => e.Id == id && e.BarnId == barnId.Value && !e.IsDeleted);
			if (entry == null) return NotFound();

			if (entry.Status != "Draft")
			{
				TempData["Error"] = "هذا القيد مُرحّل مسبقاً أو غير قابل للترحيل.";
				return RedirectToAction(nameof(Details), new { id });
			}

			var lines = entry.Lines.ToList();
			bool validAmounts = lines.Count >= 2 &&
				lines.All(l => l.Debit >= 0 && l.Credit >= 0 &&
					((l.Debit > 0 && l.Credit == 0) || (l.Credit > 0 && l.Debit == 0)) &&
					decimal.Round(l.Debit, 2) == l.Debit &&
					decimal.Round(l.Credit, 2) == l.Credit) &&
				lines.Sum(l => l.Debit) > 0 &&
				lines.Sum(l => l.Debit) == lines.Sum(l => l.Credit);

			var accountIds = lines.Select(l => l.AccountingAccountId).Distinct().ToList();
			var validAccounts = await _db.AccountingAccounts.AsNoTracking()
				.CountAsync(a => a.BarnId == barnId.Value && a.IsActive && a.IsPosting &&
								 accountIds.Contains(a.Id));
			if (!validAmounts || validAccounts != accountIds.Count)
			{
				TempData["Error"] = "القيد غير متوازن أو يحتوي على حساب غير صالح.";
				return RedirectToAction(nameof(Details), new { id });
			}

			var cashLedgerIds = await _db.MoneyAccounts.AsNoTracking()
				.Where(m => m.BarnId == barnId.Value)
				.Select(m => m.AccountingAccountId).Distinct().ToListAsync();

			var negativeChanges = lines
				.Where(l => cashLedgerIds.Contains(l.AccountingAccountId))
				.GroupBy(l => l.AccountingAccountId)
				.Select(g => new { AccountId = g.Key, Change = g.Sum(l => l.Debit - l.Credit) })
				.Where(x => x.Change < 0).ToList();

			foreach (var change in negativeChanges)
			{
				decimal currentBalance = await GetAccountBalanceAsync(barnId.Value, change.AccountId);
				if (currentBalance + change.Change < 0)
				{
					TempData["Error"] = $"الرصيد غير كافٍ للحساب رقم {change.AccountId}. " +
						$"الرصيد الحالي {currentBalance:N2} ₪، وصافي الخصم {-change.Change:N2} ₪.";
					return RedirectToAction(nameof(Details), new { id });
				}
			}

			entry.Status = "Posted";
			entry.PostedAt = DateTime.UtcNow;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = "تم ترحيل القيد بنجاح.";
		}
		catch (DbUpdateConcurrencyException)
		{
			TempData["Error"] = "تم تغيير حالة القيد من جلسة أخرى. حدّث الصفحة.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر تنفيذ العملية المالية أو الحصول على قفلها. حاول مرة أخرى.";
		}

		return RedirectToAction(nameof(Details), new { id });
	}

	// إخفاء المسودة أو عكس القيد المرحّل وحفظ أثر الإلغاء.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);
		if (barnId == null || string.IsNullOrWhiteSpace(userId)) return Forbid();

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var entry = await _db.JournalEntries
				.Include(e => e.Lines)
				.FirstOrDefaultAsync(e => e.Id == id && e.BarnId == barnId.Value && !e.IsDeleted);

			if (entry == null)
			{
				TempData["Error"] = "القيد غير موجود أو محذوف مسبقاً.";
				return RedirectToAction(nameof(Index));
			}

			if (await IsLinkedToOtherDocumentAsync(barnId.Value, entry.Id))
			{
				TempData["Error"] = "القيد مرتبط بمستند مالي (فاتورة/سند/شيك/رصيد افتتاحي/تحويل)؛ يجب الإلغاء من القسم الأصلي.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (entry.ReversalJournalEntryId.HasValue ||
				await _db.JournalEntries.AnyAsync(j => j.BarnId == barnId.Value &&
					j.ReversalJournalEntryId == entry.Id))
			{
				TempData["Error"] = "هذا قيد عكسي أو سبق عكسه ولا يمكن تكرار الإلغاء.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (entry.Status != "Draft" && entry.Status != "Posted")
			{
				TempData["Error"] = "حالة هذا القيد لا تسمح بالحذف.";
				return RedirectToAction(nameof(Details), new { id });
			}

			if (entry.Status == "Posted")
			{
				var moneyLedgerIds = await _db.MoneyAccounts.AsNoTracking()
					.Where(m => m.BarnId == barnId.Value)
					.Select(m => m.AccountingAccountId).Distinct().ToListAsync();

				// عكس التأثير: الأصل دائن يصبح مديناً والعكس.
				// نختبر صافي الخصم من كل صندوق أو بنك قبل كتابة القيد العكسي.
				var debitsFromMoney = entry.Lines
					.Where(l => moneyLedgerIds.Contains(l.AccountingAccountId))
					.GroupBy(l => l.AccountingAccountId)
					.Select(g => new { AccountId = g.Key, ReversalChange = g.Sum(l => l.Credit - l.Debit) })
					.Where(x => x.ReversalChange < 0).ToList();

				foreach (var change in debitsFromMoney)
				{
					decimal balance = await GetAccountBalanceAsync(barnId.Value, change.AccountId);
					if (balance + change.ReversalChange < 0)
					{
						TempData["Error"] = $"لا يمكن إلغاء القيد: رصيد الحساب {change.AccountId} " +
							$"هو {balance:N2} ₪ وصافي الخصم المطلوب {-change.ReversalChange:N2} ₪.";
						return RedirectToAction(nameof(Details), new { id });
					}
				}

				var reversal = new JournalEntry
				{
					BarnId = barnId.Value,
					EntryDate = DateOnly.FromDateTime(DateTime.Today),
					Description = $"عكس القيد اليدوي رقم {entry.Id}: {entry.Description}"[..Math.Min(500, $"عكس القيد اليدوي رقم {entry.Id}: {entry.Description}".Length)],
					ReferenceNumber = $"REV-JE-{entry.Id}",
					Status = "Posted",
					PostedAt = DateTime.UtcNow,
					// القيد العكسي مخفي من سجل الإدارة لكنه باقٍ في دفتر الأستاذ.
					IsDeleted = true,
					Lines = entry.Lines.Select(l => new JournalEntryLine
					{
						AccountingAccountId = l.AccountingAccountId,
						Debit = l.Credit,
						Credit = l.Debit
					}).ToList()
				};

				_db.JournalEntries.Add(reversal);
				await _db.SaveChangesAsync();
				entry.ReversalJournalEntryId = reversal.Id;
			}

			entry.IsDeleted = true;
			entry.DeletedAtUtc = DateTime.UtcNow;
			entry.DeletedByUserId = userId;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();

			TempData["Success"] = entry.Status == "Draft"
				? "تم حذف مسودة القيد من السجل."
				: "تم إلغاء القيد وعكس أثره المحاسبي وإخفاؤه من السجل.";
			return RedirectToAction(nameof(Index));
		}
		catch (DbUpdateConcurrencyException)
		{
			TempData["Error"] = "تم تعديل القيد من جلسة أخرى. حدّث الصفحة وحاول مجدداً.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر إتمام عملية الإلغاء المالي. حاول مجدداً.";
		}
		return RedirectToAction(nameof(Index));
	}
}
