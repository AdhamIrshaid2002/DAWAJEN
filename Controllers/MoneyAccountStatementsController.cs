
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public class MoneyAccountStatementsController : Controller
{
	private readonly ApplicationDbContext _db;
	private readonly UserManager<ApplicationUser> _users;

	public MoneyAccountStatementsController(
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

	[HttpGet]
	public async Task<IActionResult> Details(
		int id,
		DateOnly? fromDate,
		DateOnly? toDate)
	{
		int? barnId = await GetBarnIdAsync();

		if (barnId == null)
			return Forbid();

		if (fromDate.HasValue &&
			toDate.HasValue &&
			fromDate.Value > toDate.Value)
		{
			return BadRequest(
				"تاريخ البداية يجب ألا يكون بعد تاريخ النهاية.");
		}

		// السماح بعرض حسابات البركس الحالي فقط
		var moneyAccount = await _db.MoneyAccounts
			.AsNoTracking()
			.Include(x => x.AccountingAccount)
			.FirstOrDefaultAsync(x =>
				x.Id == id &&
				x.BarnId == barnId.Value &&
				x.AccountingAccount.BarnId == barnId.Value);

		if (moneyAccount == null)
			return NotFound();

		int accountingAccountId =
			moneyAccount.AccountingAccountId;

		var model = new MoneyAccountStatementViewModel
		{
			MoneyAccountId = moneyAccount.Id,
			MoneyAccountName = moneyAccount.Name,
			MoneyAccountKind = moneyAccount.Kind,
			AccountingCode =
				moneyAccount.AccountingAccount.Code,
			AccountingName =
				moneyAccount.AccountingAccount.Name,
			FromDate = fromDate,
			ToDate = toDate
		};

		// جميع حركات هذا الحساب من القيود المُرحّلة
		var postedEntries = _db.JournalEntries
			.AsNoTracking()
			.Where(entry =>
				entry.BarnId == barnId.Value &&
				entry.Status == "Posted");

		// الرصيد قبل بداية الفترة المحددة
		if (fromDate.HasValue)
		{
			model.OpeningBalance = await postedEntries
				.Where(entry =>
					entry.EntryDate < fromDate.Value)
				.SelectMany(entry => entry.Lines)
				.Where(line =>
					line.AccountingAccountId ==
					accountingAccountId)
				.SumAsync(line =>
					(decimal?)(line.Debit - line.Credit))
				?? 0m;
		}

		// استخراج الحركات داخل الفترة
		var periodEntries = postedEntries;

		if (fromDate.HasValue)
		{
			periodEntries = periodEntries.Where(entry =>
				entry.EntryDate >= fromDate.Value);
		}

		if (toDate.HasValue)
		{
			periodEntries = periodEntries.Where(entry =>
				entry.EntryDate <= toDate.Value);
		}

		var movements = await periodEntries
			.SelectMany(entry =>
				entry.Lines
					.Where(line =>
						line.AccountingAccountId ==
						accountingAccountId)
					.Select(line => new
					{
						EntryId = entry.Id,
						LineId = line.Id,
						entry.EntryDate,
						entry.Description,
						entry.ReferenceNumber,
						line.Debit,
						line.Credit
					}))
			.OrderBy(x => x.EntryDate)
			.ThenBy(x => x.EntryId)
			.ThenBy(x => x.LineId)
			.ToListAsync();

		decimal runningBalance = model.OpeningBalance;

		foreach (var movement in movements)
		{
			runningBalance +=
				movement.Debit - movement.Credit;

			model.Rows.Add(
				new MoneyAccountStatementRowViewModel
				{
					JournalEntryId = movement.EntryId,
					JournalEntryLineId = movement.LineId,
					EntryDate = movement.EntryDate,
					Description = movement.Description,
					ReferenceNumber =
						movement.ReferenceNumber,
					Debit = movement.Debit,
					Credit = movement.Credit,
					RunningBalance = runningBalance
				});
		}

		model.TotalDebit =
			model.Rows.Sum(x => x.Debit);

		model.TotalCredit =
			model.Rows.Sum(x => x.Credit);

		model.ClosingBalance = runningBalance;

		return View(model);
	}
}
