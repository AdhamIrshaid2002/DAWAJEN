using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "Employee")]
public sealed class PartyStatementsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public PartyStatementsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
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

    [HttpGet]
    public async Task<IActionResult> Details(int id, string type = "Customer", DateOnly? from = null, DateOnly? to = null)
    {
        var barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        if (type is not ("Customer" or "Supplier")) return BadRequest();
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            TempData["Error"] = "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية.";
            return RedirectToAction(nameof(Details), new { id, type });
        }

        var party = await _db.Parties.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.BarnId == barnId.Value && !p.IsDeleted);
        if (party == null) return NotFound();
        if ((type == "Customer" && !party.IsCustomer) || (type == "Supplier" && !party.IsSupplier))
            return BadRequest("هذه الجهة ليست مسجلة بهذا النوع.");

        bool customer = type == "Customer";
        string voucherType = customer ? "Receipt" : "Payment";
        string accountCode = customer ? "1140" : "2110";

        // Read the authoritative PARTY opening-balance records; do not independently pull
        // their journal lines, or the same opening balance would be counted twice.
        var openings = await _db.PartyOpeningBalances.AsNoTracking()
            .Where(o => o.BarnId == barnId.Value && o.PartyId == id && o.Direction == type &&
                        o.JournalEntry.BarnId == barnId.Value && o.JournalEntry.Status == "Posted")
            .Select(o => new
            {
                o.Id, o.OpeningDate, o.Amount, o.Description,
                o.IsReversed, o.ReversedAtUtc, o.ReversalJournalEntryId,
                ReversalPosted = o.ReversalJournalEntryId.HasValue &&
                    _db.JournalEntries.Any(j => j.Id == o.ReversalJournalEntryId.Value &&
                        j.BarnId == barnId.Value && j.Status == "Posted")
            })
            .ToListAsync();

        var vouchers = await _db.CashVouchers.AsNoTracking()
            .Where(v => v.BarnId == barnId.Value && v.PartyId == id &&
                        v.Type == voucherType &&
                        (v.Status == "Posted" || v.Status == "Reversed") &&
                        v.CounterAccountingAccount.BarnId == barnId.Value &&
                        v.CounterAccountingAccount.Code == accountCode &&
                        v.JournalEntry.BarnId == barnId.Value &&
                        v.JournalEntry.Status == "Posted")
            .Select(v => new
            {
                v.Id, v.VoucherNumber, v.VoucherDate, v.Amount, v.Description,
                v.Status, v.ReversedAtUtc, v.ReversalJournalEntryId,
                ReversalPosted = v.ReversalJournalEntryId.HasValue &&
                    _db.JournalEntries.Any(j => j.Id == v.ReversalJournalEntryId.Value &&
                        j.BarnId == barnId.Value && j.Status == "Posted")
            })
            .ToListAsync();

        // Only POSTED invoices contribute to AR/AP; draft cheques are not payments.
        // Cheque settlements are already included through linked CashVouchers above.
        var invoices = await _db.Invoices.AsNoTracking()
            .Where(x => x.BarnId == barnId.Value && x.PartyId == id &&
                x.Type == (customer ? "Sale" : "Purchase") && (x.Status == "Posted" || x.Status == "Cancelled") &&
                x.JournalEntryId.HasValue &&
                x.JournalEntry != null && x.JournalEntry.BarnId == barnId.Value &&
                x.JournalEntry.Status == "Posted")
            .Select(x => new
            {
                x.Id, x.InvoiceNumber, x.InvoiceDate, x.Status, x.CancelledAtUtc, x.ReversalJournalEntryId,
                ReversalPosted = x.ReversalJournalEntryId.HasValue && _db.JournalEntries.Any(j =>
                    j.Id == x.ReversalJournalEntryId.Value && j.BarnId == barnId.Value && j.Status == "Posted"),
                Amount = x.Lines.Sum(l => l.Quantity * l.UnitPrice)
            })
            .ToListAsync();

        var all = new List<PartyStatementRowViewModel>();
        foreach (var inv in invoices)
        {
            var amount = decimal.Round(inv.Amount, 2, MidpointRounding.AwayFromZero);
            all.Add(new PartyStatementRowViewModel
            {
                Date = inv.InvoiceDate, SourceType = "Invoice", SourceId = inv.Id,
                VoucherNumber = inv.InvoiceNumber,
                Description = "فاتورة " + (customer ? "مبيعات" : "مشتريات") + " مُرحّلة",
                Debit = customer ? amount : 0m,
                Credit = customer ? 0m : amount
            });
            if (inv.Status == "Cancelled" && inv.ReversalPosted && inv.CancelledAtUtc.HasValue)
                all.Add(new PartyStatementRowViewModel {
                    Date = DateOnly.FromDateTime(inv.CancelledAtUtc.Value),
                    SourceType = "Invoice", SourceId = inv.Id, VoucherNumber = inv.InvoiceNumber,
                    Description = "عكس الفاتورة الملغاة", IsReversal = true,
                    Debit = customer ? 0m : amount, Credit = customer ? amount : 0m
                });
        }
        foreach (var o in openings)
        {
            all.Add(new PartyStatementRowViewModel
            {
                Date = o.OpeningDate,
                SourceType = "PartyOpeningBalance",
                SourceId = o.Id,
                VoucherNumber = "POB-" + o.Id,
                Description = o.Description,
                Debit = customer ? o.Amount : 0m,
                Credit = customer ? 0m : o.Amount
            });

            if (o.IsReversed && o.ReversalJournalEntryId.HasValue &&
                o.ReversedAtUtc.HasValue && o.ReversalPosted)
            {
                all.Add(new PartyStatementRowViewModel
                {
                    Date = DateOnly.FromDateTime(o.ReversedAtUtc.Value),
                    SourceType = "PartyOpeningBalance", SourceId = o.Id,
                    VoucherNumber = "POB-" + o.Id,
                    Description = "عكس الرصيد الافتتاحي: " + o.Description,
                    IsReversal = true,
                    Debit = customer ? 0m : o.Amount,
                    Credit = customer ? o.Amount : 0m
                });
            }
        }

        foreach (var v in vouchers)
        {
            all.Add(new PartyStatementRowViewModel
            {
                Date = v.VoucherDate,
                SourceType = "Voucher", SourceId = v.Id, VoucherId = v.Id,
                VoucherNumber = v.VoucherNumber, Description = v.Description,
                Debit = customer ? 0m : v.Amount,
                Credit = customer ? v.Amount : 0m
            });

            if (v.Status == "Reversed" && v.ReversalJournalEntryId.HasValue &&
                v.ReversedAtUtc.HasValue && v.ReversalPosted)
            {
                all.Add(new PartyStatementRowViewModel
                {
                    Date = DateOnly.FromDateTime(v.ReversedAtUtc.Value),
                    SourceType = "Voucher", SourceId = v.Id, VoucherId = v.Id,
                    VoucherNumber = v.VoucherNumber,
                    Description = "عكس السند: " + v.Description,
                    IsReversal = true,
                    Debit = customer ? v.Amount : 0m,
                    Credit = customer ? 0m : v.Amount
                });
            }
        }

        if (openings.Any(o => o.IsReversed &&
                (!o.ReversalJournalEntryId.HasValue || !o.ReversedAtUtc.HasValue || !o.ReversalPosted)) ||
            vouchers.Any(v => v.Status == "Reversed" &&
                (!v.ReversalJournalEntryId.HasValue || !v.ReversedAtUtc.HasValue || !v.ReversalPosted)))
        {
            ViewBag.IncompleteReversalWarning =
                "توجد عملية معكوسة بمعلومات غير مكتملة؛ لا تعتمد على صافي الحركات قبل مراجعة القيود.";
        }

        var ordered = all.OrderBy(r => r.Date)
            .ThenBy(r => r.SourceType)
            .ThenBy(r => r.SourceId)
            .ThenBy(r => r.IsReversal)
            .ToList();

        // A positive number always means amount owed: by customer or to supplier.
        decimal SignedChange(PartyStatementRowViewModel row) =>
            customer ? row.Debit - row.Credit : row.Credit - row.Debit;

        decimal opening = from.HasValue
            ? ordered.Where(r => r.Date < from.Value).Sum(SignedChange)
            : 0m;

        var selected = ordered.Where(r =>
            (!from.HasValue || r.Date >= from.Value) &&
            (!to.HasValue || r.Date <= to.Value)).ToList();

        decimal balance = opening;
        foreach (var row in selected)
        {
            balance += SignedChange(row);
            row.RunningMovement = balance;
        }

        return View(new PartyStatementViewModel
        {
            PartyId = party.Id,
            PartyName = party.Name,
            AccountType = type,
            From = from, To = to,
            OpeningMovement = opening,
            ClosingMovement = balance,
            Rows = selected
        });
    }
}
