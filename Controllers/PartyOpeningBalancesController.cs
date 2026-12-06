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
public class PartyOpeningBalancesController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public PartyOpeningBalancesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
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
			.Select(a => (int?)a.BarnId).SingleOrDefaultAsync();
	}

	private async Task LoadOptionsAsync(PartyOpeningBalanceCreateViewModel model, int barnId)
	{
		var query = _db.Parties.AsNoTracking().Where(p =>
			p.BarnId == barnId && p.IsActive && !p.IsDeleted);
		query = model.Direction == "Supplier"
			? query.Where(p => p.IsSupplier)
			: query.Where(p => p.IsCustomer);

		model.Parties = await query.OrderBy(p => p.Name)
			.Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
			.ToListAsync();
		model.CounterAccounts = await _db.AccountingAccounts.AsNoTracking()
			.Where(a => a.BarnId == barnId && a.IsActive && a.IsPosting && a.AccountType == "Equity")
			.OrderBy(a => a.Code)
			.Select(a => new SelectListItem { Value = a.Id.ToString(), Text = a.Code + " - " + a.Name })
			.ToListAsync();
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var barnId = await GetBarnIdAsync();
		if (!barnId.HasValue) return Forbid();
		var items = await _db.PartyOpeningBalances.AsNoTracking()
			.Include(x => x.Party)
			.Where(x => x.BarnId == barnId.Value)
			.OrderByDescending(x => x.OpeningDate).ThenByDescending(x => x.Id)
			.ToListAsync();
		return View(items);
	}

	[HttpGet]
	public async Task<IActionResult> Create(int? partyId, string direction = "Customer")
	{
		var barnId = await GetBarnIdAsync();
		if (!barnId.HasValue) return Forbid();
		if (direction is not ("Customer" or "Supplier")) return BadRequest();
		var model = new PartyOpeningBalanceCreateViewModel
		{
			PartyId = partyId ?? 0,
			Direction = direction
		};
		await LoadOptionsAsync(model, barnId.Value);
		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(PartyOpeningBalanceCreateViewModel model)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);
		if (!barnId.HasValue || string.IsNullOrWhiteSpace(userId)) return Forbid();
		if (model.Direction is not ("Customer" or "Supplier")) return BadRequest();
		if (model.OpeningDate == default) ModelState.AddModelError(nameof(model.OpeningDate), "تاريخ الافتتاح مطلوب");
		if (model.Amount <= 0m || decimal.Round(model.Amount, 2) != model.Amount)
			ModelState.AddModelError(nameof(model.Amount), "المبلغ يجب أن يكون موجباً وبمنزلتين عشريتين");
		if (string.IsNullOrWhiteSpace(model.Description))
			ModelState.AddModelError(nameof(model.Description), "البيان مطلوب");
		if (!ModelState.IsValid)
		{
			await LoadOptionsAsync(model, barnId.Value);
			return View(model);
		}

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);

			var party = await _db.Parties.AsNoTracking().FirstOrDefaultAsync(p =>
				p.Id == model.PartyId && p.BarnId == barnId.Value && p.IsActive && !p.IsDeleted &&
				(model.Direction == "Customer" ? p.IsCustomer : p.IsSupplier));
			var code = model.Direction == "Customer" ? "1140" : "2110";
			var receivableOrPayable = await _db.AccountingAccounts.AsNoTracking().FirstOrDefaultAsync(a =>
				a.BarnId == barnId.Value && a.Code == code && a.IsActive && a.IsPosting &&
				a.AccountType == (model.Direction == "Customer" ? "Asset" : "Liability"));
			var counter = await _db.AccountingAccounts.AsNoTracking().FirstOrDefaultAsync(a =>
				a.Id == model.CounterAccountingAccountId && a.BarnId == barnId.Value &&
				a.IsActive && a.IsPosting && a.AccountType == "Equity");
			var exists = await _db.PartyOpeningBalances.AsNoTracking().AnyAsync(x =>
				x.BarnId == barnId.Value && x.PartyId == model.PartyId &&
				x.Direction == model.Direction && !x.IsReversed);

			if (party == null) ModelState.AddModelError(nameof(model.PartyId), "الجهة غير صالحة لهذا البركس");
			if (receivableOrPayable == null) ModelState.AddModelError(string.Empty, "حساب الذمم " + code + " غير موجود أو غير صالح");
			if (counter == null) ModelState.AddModelError(nameof(model.CounterAccountingAccountId), "اختر حساب حقوق ملكية صالحاً");
			if (exists) ModelState.AddModelError(string.Empty, "يوجد رصيد افتتاحي غير معكوس لنفس الجهة والنوع");
			if (receivableOrPayable != null && counter != null && receivableOrPayable.Id == counter.Id)
				ModelState.AddModelError(string.Empty, "الحساب المقابل لا يجوز أن يساوي حساب الذمم");
			if (!ModelState.IsValid)
			{
				await tx.RollbackAsync();
				await LoadOptionsAsync(model, barnId.Value);
				return View(model);
			}

			var reference = "POB-" + Guid.NewGuid().ToString("N")[..16];
			var customer = model.Direction == "Customer";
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
					new() { AccountingAccountId = receivableOrPayable!.Id,
						Debit = customer ? model.Amount : 0m,
						Credit = customer ? 0m : model.Amount },
					new() { AccountingAccountId = counter!.Id,
						Debit = customer ? 0m : model.Amount,
						Credit = customer ? model.Amount : 0m }
				}
			};
			_db.PartyOpeningBalances.Add(new PartyOpeningBalance
			{
				BarnId = barnId.Value,
				PartyId = party!.Id,
				Direction = model.Direction,
				OpeningDate = model.OpeningDate,
				Amount = model.Amount,
				CounterAccountingAccountId = counter!.Id,
				Description = model.Description.Trim(),
				JournalEntry = journal,
				CreatedByUserId = userId,
				CreatedAtUtc = DateTime.UtcNow
			});

			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = "تم تسجيل الرصيد الافتتاحي وقيده المحاسبي بنجاح.";
			return RedirectToAction(nameof(Index));
		}
		catch (DbUpdateException)
		{
			_db.ChangeTracker.Clear();
			ModelState.AddModelError(string.Empty, "تعذر الحفظ؛ تحقق من عدم وجود رصيد افتتاحي مكرر");
		}
		catch (InvalidOperationException)
		{
			_db.ChangeTracker.Clear();
			ModelState.AddModelError(string.Empty, "تعذر إتمام العملية المالية أو الحصول على القفل");
		}

		await LoadOptionsAsync(model, barnId.Value);
		return View(model);
	}

	// Reversal is the safe accounting equivalent of deletion of a posted opening balance.
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var barnId = await GetBarnIdAsync();
		var userId = _users.GetUserId(User);
		if (!barnId.HasValue || string.IsNullOrWhiteSpace(userId)) return Forbid();

		try
		{
			await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
			await FinancialLockService.LockBarnAsync(_db, barnId.Value);
			var opening = await _db.PartyOpeningBalances.FirstOrDefaultAsync(x =>
				x.Id == id && x.BarnId == barnId.Value);
			if (opening == null) return NotFound();
			if (opening.IsReversed || opening.ReversalJournalEntryId.HasValue)
			{
				TempData["Error"] = "الرصيد الافتتاحي معكوس مسبقاً.";
				return RedirectToAction(nameof(Index));
			}

			var original = await _db.JournalEntries.AsNoTracking()
				.Include(j => j.Lines)
				.FirstOrDefaultAsync(j => j.Id == opening.JournalEntryId &&
					j.BarnId == barnId.Value && j.Status == "Posted");
			if (original == null || original.Lines.Count != 2 ||
				original.Lines.Sum(l => l.Debit) <= 0m ||
				original.Lines.Sum(l => l.Debit) != original.Lines.Sum(l => l.Credit))
			{
				TempData["Error"] = "القيد الافتتاحي غير صالح للعكس.";
				return RedirectToAction(nameof(Index));
			}

			// Do not allow reversal of a changed/unexpected accounting journal.
			var expectedAccountCode = opening.Direction == "Customer" ? "1140" : "2110";
			var accountId = await _db.AccountingAccounts.AsNoTracking()
				.Where(a => a.BarnId == barnId.Value && a.Code == expectedAccountCode)
				.Select(a => (int?)a.Id).FirstOrDefaultAsync();
			if (!accountId.HasValue || !original.Lines.Any(l => l.AccountingAccountId == accountId.Value) ||
				!original.Lines.Any(l => l.AccountingAccountId == opening.CounterAccountingAccountId))
			{
				TempData["Error"] = "القيد الافتتاحي لا يطابق حساب الذمم والحساب المقابل.";
				return RedirectToAction(nameof(Index));
			}

			var reversal = new JournalEntry
			{
				BarnId = barnId.Value,
				EntryDate = DateOnly.FromDateTime(DateTime.Today),
				Description = "عكس رصيد افتتاحي للجهة رقم " + opening.PartyId,
				ReferenceNumber = "REV-POB-" + opening.Id,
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
			opening.IsReversed = true;
			opening.ReversalJournalEntryId = reversal.Id;
			opening.ReversedAtUtc = DateTime.UtcNow;
			opening.ReversedByUserId = userId;
			await _db.SaveChangesAsync();
			await tx.CommitAsync();
			TempData["Success"] = "تم إلغاء الرصيد الافتتاحي بقيد عكسي مع الاحتفاظ بالأثر للمراجعة.";
		}
		catch (DbUpdateException)
		{
			TempData["Error"] = "تعذر إلغاء الرصيد بسبب تعارض في البيانات.";
		}
		catch (InvalidOperationException)
		{
			TempData["Error"] = "تعذر إتمام العملية المالية أو الحصول على القفل.";
		}
		return RedirectToAction(nameof(Index));
	}
}
