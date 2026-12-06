using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Dawajen.Services;
using System.Threading.Tasks;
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
public class InvoicesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public InvoicesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    private async Task<int?> GetBarnIdAsync()
    {
        string? uid = _users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(uid)) return null;
        return await _db.BarnAssignments.AsNoTracking()
            .Where(a => a.UserId == uid && a.Barn.IsActive)
            .Select(a => (int?)a.BarnId).SingleOrDefaultAsync();
    }

    private async Task LoadOptionsAsync(InvoiceFormViewModel model, int barnId)
    {
        model.StockItems = await _db.FarmStockItems.AsNoTracking()
            .Where(x => x.BarnId == barnId && x.IsActive && !x.IsDeleted)
            .OrderBy(x => x.Name)
            .Select(x => new SelectListItem { Value = x.Id.ToString(),
                Text = x.Code + " — " + x.Name + " (" + x.Unit + ")" })
            .ToListAsync();
        model.Parties = await _db.Parties.AsNoTracking()
            .Where(p => p.BarnId == barnId && p.IsActive && !p.IsDeleted &&
                        (model.Type == "Sale" ? p.IsCustomer : p.IsSupplier))
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
            .ToListAsync();
        model.CashAccounts = await _db.MoneyAccounts.AsNoTracking()
            .Where(m => m.BarnId == barnId && m.Kind == "Cash" && m.IsActive &&
                m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting && m.AccountingAccount.BarnId == barnId)
            .OrderBy(m => m.Name).Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name }).ToListAsync();
        model.BankAccounts = await _db.MoneyAccounts.AsNoTracking()
            .Where(m => m.BarnId == barnId && m.Kind == "Bank" && m.IsActive &&
                m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting && m.AccountingAccount.BarnId == barnId)
            .OrderBy(m => m.Name).Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name }).ToListAsync();
        model.Cycles = await _db.ProductionCycles.AsNoTracking()
            .Where(c => c.BarnId == barnId)
            .OrderByDescending(c => c.Id)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.CycleName })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? type)
    {
        int? barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        var query = _db.Invoices.AsNoTracking().Include(x => x.Party)
            .Include(x => x.Lines).Include(x => x.ChequeDrafts)
            .Where(x => x.BarnId == barnId.Value && !x.IsDeleted);
        if (type == "Sale" || type == "Purchase") query = query.Where(x => x.Type == type);
        ViewBag.Type = type;
        return View(await query.OrderByDescending(x => x.InvoiceDate)
            .ThenByDescending(x => x.Id).Take(200).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create(string type = "Sale")
    {
        int? barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        if (type is not ("Sale" or "Purchase")) return BadRequest();
        var model = new InvoiceFormViewModel { Type = type,
            Lines = new() { new InvoiceLineInputViewModel() } };
        await LoadOptionsAsync(model, barnId.Value);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InvoiceFormViewModel model)
    {
        int? barnId = await GetBarnIdAsync();
        string? uid = _users.GetUserId(User);
        if (!barnId.HasValue || string.IsNullOrWhiteSpace(uid)) return Forbid();
        await ValidateFormAsync(model, barnId.Value);
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model, barnId.Value);
            return View(model);
        }
        Invoice invoice = BuildInvoice(model, barnId.Value, uid);
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم حفظ الفاتورة كمسودة. لم يتم ترحيل أي قيد أو إنشاء شيك مالي.";
        return RedirectToAction(nameof(Details), new { id = invoice.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        int? barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        var invoice = await GetInvoiceAsync(id, barnId.Value);
        if (invoice == null) return NotFound();
        var model = new InvoiceFormViewModel
        {
            Id = invoice.Id, Type = invoice.Type, InvoiceDate = invoice.InvoiceDate,
            PartyId = invoice.PartyId, ProductionCycleId = invoice.ProductionCycleId,
            CashPlanned = invoice.CashPlanned, BankPlanned = invoice.BankPlanned,
            CashMoneyAccountId = invoice.CashMoneyAccountId,
            BankMoneyAccountId = invoice.BankMoneyAccountId,
            Notes = invoice.Notes,
            Lines = invoice.Lines.OrderBy(x => x.Id).Select(x => new InvoiceLineInputViewModel
            {
                FarmStockItemId = x.FarmStockItemId,
                IsLiveBirdSale = x.IsLiveBirdSale,
                Description = x.Description, Unit = x.Unit, Quantity = x.Quantity,
                UnitPrice = x.UnitPrice
            }).ToList(),
            Cheques = invoice.ChequeDrafts.OrderBy(x => x.Id).Select(x => new InvoiceChequeInputViewModel
            {
                ChequeNumber = x.ChequeNumber, BankName = x.BankName,
                IssueDate = x.IssueDate, DueDate = x.DueDate, Amount = x.Amount
            }).ToList()
        };
        await LoadOptionsAsync(model, barnId.Value);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InvoiceFormViewModel model)
    {
        int? barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        if (model.Id != id) return BadRequest();
        var invoice = await GetInvoiceAsync(id, barnId.Value);
        if (invoice == null) return NotFound();
        if (invoice.Type != model.Type)
            ModelState.AddModelError(nameof(model.Type), "لا يمكن تغيير نوع الفاتورة بعد إنشائها.");
        await ValidateFormAsync(model, barnId.Value);
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model, barnId.Value);
            return View(model);
        }
        invoice.InvoiceDate = model.InvoiceDate;
        invoice.PartyId = model.PartyId;
        invoice.ProductionCycleId = model.ProductionCycleId;
        invoice.CashPlanned = model.CashPlanned;
        invoice.BankPlanned = model.BankPlanned;
        invoice.CashMoneyAccountId = model.CashMoneyAccountId;
        invoice.BankMoneyAccountId = model.BankMoneyAccountId;
        invoice.Notes = model.Notes?.Trim();
        _db.InvoiceLines.RemoveRange(invoice.Lines);
        _db.InvoiceChequeDrafts.RemoveRange(invoice.ChequeDrafts);
        invoice.Lines = model.Lines.Select(ToLine).ToList();
        invoice.ChequeDrafts = model.Cheques.Select(ToChequeDraft).ToList();
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم تعديل المسودة بنجاح، دون التأثير على المحاسبة.";
        return RedirectToAction(nameof(Details), new { id });
    }

	// Read-only printable invoice. Tenant scope is enforced before loading data.
	[HttpGet]
	public async Task<IActionResult> Print(int id)
	{
		int? barnId = await GetBarnIdAsync();
		if (!barnId.HasValue) return Forbid();

		var invoice = await _db.Invoices.AsNoTracking()
			.Include(x => x.Party)
			.Include(x => x.Barn)
			.Include(x => x.Lines)
			.Include(x => x.ChequeDrafts)
			.FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId.Value && !x.IsDeleted);

		if (invoice == null) return NotFound();
		return View(invoice);
	}

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        int? barnId = await GetBarnIdAsync();
        if (!barnId.HasValue) return Forbid();
        var invoice = await _db.Invoices.AsNoTracking().Include(x => x.Party)
            .Include(x => x.Lines).Include(x => x.ChequeDrafts)
            .FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId.Value && !x.IsDeleted);
        if (invoice == null) return NotFound();
        var accounts = await _db.AccountingAccounts.AsNoTracking()
            .Where(a => a.BarnId == barnId.Value && a.IsActive && a.IsPosting &&
                (invoice.Type == "Sale" ? a.AccountType == "Revenue" :
                    a.AccountType == "Cost" || a.AccountType == "Expense"))
            .OrderBy(a => a.Code)
            .Select(a => new SelectListItem { Value = a.Id.ToString(),
                Text = a.Code + " — " + a.Name })
            .ToListAsync();
        ViewBag.PostingAccounts = accounts;
        return View(invoice);
    }


    // Posts the invoice once and creates its pending cheques in one SQL transaction.
    // No bank/cash balance changes are performed by this action.
    // Existing cheque lifecycle settles them later via the ChequesController.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(int id, int postingAccountId)
    {
        int? barnId = await GetBarnIdAsync();
        string? userId = _users.GetUserId(User);
        if (!barnId.HasValue || string.IsNullOrWhiteSpace(userId)) return Forbid();

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            await FinancialLockService.LockBarnAsync(_db, barnId.Value);

            var invoice = await _db.Invoices.Include(x => x.Lines)
                .Include(x => x.ChequeDrafts)
                .FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId.Value && !x.IsDeleted);
            if (invoice == null) return NotFound();
            if (invoice.Status != "Draft" || invoice.JournalEntryId.HasValue)
            {
                TempData["Error"] = "هذه الفاتورة مُرحّلة بالفعل ولا يمكن ترحيلها مرة أخرى.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (invoice.Lines.Count == 0 || invoice.Lines.Count > 30 || invoice.ChequeDrafts.Count > 20)
                throw new InvalidOperationException("بنود الفاتورة أو عدد الشيكات غير صالح.");

            bool partyOk = await _db.Parties.AsNoTracking().AnyAsync(x =>
                x.Id == invoice.PartyId && x.BarnId == barnId.Value && !x.IsDeleted &&
                (invoice.Type == "Sale" ? x.IsCustomer : x.IsSupplier));
            if (!partyOk) throw new InvalidOperationException("العميل أو المورد لا يتبع البركس.");

            decimal total = 0m;
            foreach (var line in invoice.Lines)
            {
                if (string.IsNullOrWhiteSpace(line.Description) || line.Quantity <= 0 ||
                    line.UnitPrice < 0 || decimal.Round(line.Quantity, 3) != line.Quantity ||
                    decimal.Round(line.UnitPrice, 2) != line.UnitPrice)
                    throw new InvalidOperationException("يوجد بند غير صالح في الفاتورة.");
                total += line.Quantity * line.UnitPrice;
            }
            total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
            if (total <= 0m || total > 999999999999m)
                throw new InvalidOperationException("قيمة الفاتورة غير صالحة.");
            if (invoice.CashPlanned < 0m || invoice.BankPlanned < 0m ||
                invoice.CashPlanned + invoice.BankPlanned + invoice.ChequeDrafts.Sum(x => x.Amount) > total)
                throw new InvalidOperationException("مجموع الدفعات والشيكات يتجاوز إجمالي الفاتورة.");
            if (invoice.CashPlanned > 0m && !invoice.CashMoneyAccountId.HasValue ||
                invoice.BankPlanned > 0m && !invoice.BankMoneyAccountId.HasValue)
                throw new InvalidOperationException("حدد الصندوق والحساب البنكي في تعديل المسودة أولاً.");
			if (invoice.ChequeDrafts.Sum(x => x.Amount) > total)
                throw new InvalidOperationException("قيمة الشيكات تتجاوز إجمالي الفاتورة.");

            string direction = invoice.Type == "Sale" ? "Received" : "Issued";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in invoice.ChequeDrafts)
            {
                if (item.PostedChequeId.HasValue || item.Amount <= 0m ||
                    decimal.Round(item.Amount, 2) != item.Amount ||
                    string.IsNullOrWhiteSpace(item.ChequeNumber) ||
                    string.IsNullOrWhiteSpace(item.BankName) ||
                    item.IssueDate == default || item.DueDate < item.IssueDate ||
                    !seen.Add(item.BankName.Trim() + "|" + item.ChequeNumber.Trim()))
                    throw new InvalidOperationException("بيانات أحد الشيكات غير صحيحة أو مكررة.");
                bool exists = await _db.Cheques.AsNoTracking().AnyAsync(x =>
                    x.BarnId == barnId.Value && !x.IsDeleted && x.Direction == direction &&
                    x.BankName == item.BankName && x.ChequeNumber == item.ChequeNumber);
                if (exists)
                    throw new InvalidOperationException($"الشيك رقم {item.ChequeNumber} موجود مسبقاً في صندوق الشيكات.");
            }

            // Live-bird movements are derived solely from posted sale-invoice lines.
            // Barn-wide app-lock above serializes this check with every other posting.
            await VerifyCycleBirdSaleAsync(invoice, barnId.Value);

            string controlCode = invoice.Type == "Sale" ? "1140" : "2110";
            string controlType = invoice.Type == "Sale" ? "Asset" : "Liability";
            var control = await _db.AccountingAccounts.AsNoTracking().FirstOrDefaultAsync(a =>
                a.BarnId == barnId.Value && a.Code == controlCode &&
                a.AccountType == controlType && a.IsActive && a.IsPosting);
            var postingAccount = await _db.AccountingAccounts.AsNoTracking().FirstOrDefaultAsync(a =>
                a.Id == postingAccountId && a.BarnId == barnId.Value && a.IsActive &&
                a.IsPosting && (invoice.Type == "Sale" ? a.AccountType == "Revenue" :
                    a.AccountType == "Cost" || a.AccountType == "Expense"));
            if (control == null || postingAccount == null || control.Id == postingAccount.Id)
                throw new InvalidOperationException("حساب الذمم 1140/2110 أو حساب الإيراد/المصروف غير صالح.");

            var journal = new JournalEntry
            {
                BarnId = barnId.Value,
                EntryDate = invoice.InvoiceDate,
                ReferenceNumber = invoice.InvoiceNumber,
                Description = $"ترحيل فاتورة {(invoice.Type == "Sale" ? "بيع" : "شراء")} {invoice.InvoiceNumber}",
                Status = "Posted",
                PostedAt = DateTime.UtcNow,
                Lines = invoice.Type == "Sale"
                    ? new List<JournalEntryLine>
                    {
                        new() { AccountingAccountId = control.Id, Debit = total, Credit = 0m },
                        new() { AccountingAccountId = postingAccount.Id, Debit = 0m, Credit = total }
                    }
                    : new List<JournalEntryLine>
                    {
                        new() { AccountingAccountId = postingAccount.Id, Debit = total, Credit = 0m },
                        new() { AccountingAccountId = control.Id, Debit = 0m, Credit = total }
                    }
            };
            // Auto receipt/issue of linked stock lines, atomically with financial posting.
            // Non-stock lines never affect stock quantities.
            await PostStockMovementsAsync(invoice, barnId.Value, userId);
            _db.JournalEntries.Add(journal);
            await _db.SaveChangesAsync();

            if (invoice.CashPlanned > 0m)
                invoice.CashVoucherId = await CreateInvoiceVoucherAsync(invoice, barnId.Value, userId,
                    invoice.CashMoneyAccountId!.Value, "Cash", invoice.CashPlanned, control.Id);
            if (invoice.BankPlanned > 0m)
                invoice.BankVoucherId = await CreateInvoiceVoucherAsync(invoice, barnId.Value, userId,
                    invoice.BankMoneyAccountId!.Value, "Bank", invoice.BankPlanned, control.Id);

            foreach (var draft in invoice.ChequeDrafts)
            {
                var cheque = new Cheque
                {
                    BarnId = barnId.Value,
                    Direction = direction,
                    ChequeNumber = draft.ChequeNumber.Trim(),
                    BankName = draft.BankName.Trim(),
                    IssueDate = draft.IssueDate,
                    DueDate = draft.DueDate,
                    Amount = draft.Amount,
                    Currency = "ILS",
                    PartyId = invoice.PartyId,
                    Notes = "من الفاتورة " + invoice.InvoiceNumber,
                    Status = "Pending",
                    CreatedByUserId = userId,
                    CreatedAtUtc = DateTime.UtcNow
                };
                _db.Cheques.Add(cheque);
                await _db.SaveChangesAsync();
                draft.PostedChequeId = cheque.Id;
            }
            invoice.JournalEntryId = journal.Id;
            invoice.Status = "Posted";
            invoice.PostedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Success"] = "تم ترحيل الفاتورة إلى الذمم وإنشاء شيكات قيد المتابعة بنجاح. الشيكات لا تؤثر على البنك قبل التحصيل أو الصرف.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "تعذّر الترحيل بسبب تعارض في البيانات. لم يتم ترحيل الفاتورة جزئياً.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // This is a read/validation step. No second bird-stock table is decremented.
    private async Task VerifyCycleBirdSaleAsync(Invoice invoice, int barnId)
    {
        var birdLines = invoice.Lines.Where(l => l.IsLiveBirdSale).ToList();
        if (birdLines.Count == 0) return;
        if (invoice.Type != "Sale" || !invoice.ProductionCycleId.HasValue)
            throw new InvalidOperationException("بيع الدجاج الحي يحتاج فاتورة مبيعات ودورة تربية محددة.");
        if (birdLines.Any(l => l.FarmStockItemId.HasValue || l.Unit != "طير" ||
                l.Quantity <= 0m || decimal.Truncate(l.Quantity) != l.Quantity))
            throw new InvalidOperationException("بند بيع الدجاج يجب أن يكون غير مخزني وبوحدة طير وكمية صحيحة.");

        int cycleId = invoice.ProductionCycleId.Value;
        var cycle = await _db.ProductionCycles.AsNoTracking().FirstOrDefaultAsync(c =>
            c.Id == cycleId && c.BarnId == barnId);
        if (cycle == null || cycle.Status != "Active")
            throw new InvalidOperationException("لا يمكن بيع دجاج من دورة غير نشطة أو لا تتبع البركس.");

        int dead = await _db.DailyMortalities.AsNoTracking()
            .Where(d => d.ProductionCycleId == cycleId && d.ProductionCycle.BarnId == barnId)
            .SumAsync(d => (int?)d.DeadCount) ?? 0;
        decimal alreadySold = await _db.InvoiceLines.AsNoTracking()
            .Where(l => l.IsLiveBirdSale && l.Invoice.BarnId == barnId &&
                l.Invoice.ProductionCycleId == cycleId &&
                l.Invoice.Type == "Sale" && l.Invoice.Status == "Posted" && !l.Invoice.IsDeleted)
            .SumAsync(l => (decimal?)l.Quantity) ?? 0m;
        decimal thisSale = birdLines.Sum(l => l.Quantity);
        if (thisSale > cycle.InitialChickCount - dead - alreadySold)
            throw new InvalidOperationException(
                $"كمية الدجاج تتجاوز المتاح في الدورة. المتاح: {Math.Max(0m, cycle.InitialChickCount-dead-alreadySold):N0} طير.");
    }

    // Called from the invoice Post action after acquiring the barn app-lock.
    private async Task PostStockMovementsAsync(Invoice invoice, int barnId, string userId)
    {
        var linkedLines = invoice.Lines.Where(x => x.FarmStockItemId.HasValue).ToList();
        if (linkedLines.Count == 0) return;
        var ids = linkedLines.Select(x => x.FarmStockItemId!.Value).Distinct().ToList();
        var items = await _db.FarmStockItems.Where(x => x.BarnId == barnId &&
            ids.Contains(x.Id) && x.IsActive && !x.IsDeleted).ToDictionaryAsync(x => x.Id);
        if (items.Count != ids.Count)
            throw new InvalidOperationException("أحد أصناف المخزون موقوف أو غير تابع للبركس.");
        bool receipt = invoice.Type == "Purchase";
        foreach (var line in linkedLines)
        {
            var item = items[line.FarmStockItemId!.Value];
            if (item.Unit != line.Unit || line.Quantity <= 0m)
                throw new InvalidOperationException("وحدة أو كمية البند لا تطابق الصنف المخزني.");
            if (await _db.FarmStockMovements.AnyAsync(x => x.InvoiceLineId == line.Id))
                throw new InvalidOperationException("هذا البند له حركة مخزون مسجلة مسبقاً.");
            decimal cost;
            if (receipt)
            {
                cost = line.UnitPrice;
                decimal newQty = item.QuantityOnHand + line.Quantity;
                if (newQty > 999999999999m) throw new InvalidOperationException("رصيد المخزون تجاوز الحد المسموح.");
                item.AverageUnitCost = decimal.Round(
                    (item.QuantityOnHand * item.AverageUnitCost + line.Quantity * cost) / newQty,
                    4, MidpointRounding.AwayFromZero);
                item.QuantityOnHand = newQty;
            }
            else
            {
                if (item.QuantityOnHand < line.Quantity)
                    throw new InvalidOperationException($"رصيد الصنف {item.Name} لا يكفي: المتاح {item.QuantityOnHand:N3} {item.Unit}.");
                cost = item.AverageUnitCost;
                item.QuantityOnHand -= line.Quantity;
                if (item.QuantityOnHand == 0m) item.AverageUnitCost = 0m;
            }
            _db.FarmStockMovements.Add(new FarmStockMovement
            {
                BarnId = barnId, FarmStockItemId = item.Id,
                Kind = receipt ? "Receipt" : "Issue", MovementDate = invoice.InvoiceDate,
                Quantity = line.Quantity, UnitCost = cost,
                ProductionCycleId = invoice.ProductionCycleId,
                InvoiceLineId = line.Id,
                Description = "حركة تلقائية من الفاتورة " + invoice.InvoiceNumber,
                CreatedByUserId = userId
            });
        }
        // No SaveChanges: enclosing Post() commits stock, journal, cheques and vouchers together.
    }

    // Called only from inside a locked SQL transaction.
    private async Task<int> CreateInvoiceVoucherAsync(Invoice invoice, int barnId, string userId,
        int moneyId, string kind, decimal amount, int controlId)
    {
        var money = await _db.MoneyAccounts.AsNoTracking().FirstOrDefaultAsync(m =>
            m.Id == moneyId && m.BarnId == barnId && m.Kind == kind && m.IsActive &&
            m.AccountingAccount.IsActive && m.AccountingAccount.IsPosting && m.AccountingAccount.BarnId == barnId);
        if (money == null || money.AccountingAccountId == controlId)
            throw new InvalidOperationException("حساب الصندوق/البنك غير صالح لهذه الفاتورة.");
        bool receipt = invoice.Type == "Sale";
        if (!receipt)
        {
            decimal balance = await LedgerBalanceAsync(barnId, money.AccountingAccountId);
            if (balance < amount)
                throw new InvalidOperationException($"رصيد {money.Name} غير كافٍ للصرف: المتاح {balance:N2} ₪.");
        }
        string number = (receipt ? "RC-INV-" : "PY-INV-") +
            invoice.Id + "-" + kind.ToUpperInvariant();
        var journal = NewPostedJournal(barnId, invoice.InvoiceDate, number,
            $"{(receipt ? "قبض" : "صرف")} {kind} للفاتورة {invoice.InvoiceNumber}",
            receipt ? money.AccountingAccountId : controlId,
            receipt ? controlId : money.AccountingAccountId, amount);
        _db.JournalEntries.Add(journal);
        await _db.SaveChangesAsync();
        var voucher = new CashVoucher
        {
            BarnId = barnId, VoucherNumber = number, VoucherDate = invoice.InvoiceDate,
            Type = receipt ? "Receipt" : "Payment", MoneyAccountId = moneyId,
            CounterAccountingAccountId = controlId, PartyId = invoice.PartyId,
            Amount = amount, Description = journal.Description,
            ExternalReference = invoice.InvoiceNumber, Status = "Posted",
            JournalEntryId = journal.Id, IdempotencyKey = Guid.NewGuid(),
            CreatedByUserId = userId, CreatedAtUtc = DateTime.UtcNow
        };
        _db.CashVouchers.Add(voucher);
        await _db.SaveChangesAsync();
        return voucher.Id;
    }

    private async Task<decimal> LedgerBalanceAsync(int barnId, int accountId) =>
        await _db.JournalEntries.AsNoTracking().Where(j => j.BarnId == barnId && j.Status == "Posted")
            .SelectMany(j => j.Lines).Where(l => l.AccountingAccountId == accountId)
            .SumAsync(l => (decimal?)(l.Debit - l.Credit)) ?? 0m;

    private static JournalEntry NewPostedJournal(int barnId, DateOnly date, string reference,
        string description, int debitId, int creditId, decimal amount) => new()
    {
        BarnId = barnId, EntryDate = date, ReferenceNumber = reference,
        Description = description, Status = "Posted", PostedAt = DateTime.UtcNow,
        Lines = new List<JournalEntryLine> {
            new() { AccountingAccountId = debitId, Debit = amount, Credit = 0m },
            new() { AccountingAccountId = creditId, Debit = 0m, Credit = amount }
        }
    };

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelPosted(int id, string reason)
    {
        int? barnId = await GetBarnIdAsync();
        string? userId = _users.GetUserId(User);
        if (!barnId.HasValue || string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5 || reason.Trim().Length > 300)
        {
            TempData["Error"] = "أدخل سبب إلغاء واضحاً (5 إلى 300 حرف).";
            return RedirectToAction(nameof(Details), new { id });
        }
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            await FinancialLockService.LockBarnAsync(_db, barnId.Value);
            var invoice = await _db.Invoices.Include(x => x.ChequeDrafts)
                .FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId && !x.IsDeleted);
            if (invoice == null) return NotFound();
            if (invoice.Status != "Posted" || !invoice.JournalEntryId.HasValue || invoice.ReversalJournalEntryId.HasValue)
                throw new InvalidOperationException("الفاتورة غير قابلة للإلغاء أو سبق إلغاؤها.");
            // Do not cancel an invoice while its inventory receipts/issues remain posted.
            // Undoing an inventory receipt could invalidate later issues and average costs.
            // An explicit, audited stock-reversal workflow is required first.
            bool hasLinkedInventory = await _db.FarmStockMovements.AsNoTracking()
                .AnyAsync(m => m.BarnId == barnId.Value && m.InvoiceLineId.HasValue &&
                    m.InvoiceLine!.InvoiceId == invoice.Id);
            if (hasLinkedInventory)
                throw new InvalidOperationException(
                    "لا يمكن إلغاء فاتورة لها حركات مخزون؛ يلزم مسار عكس مخزني معتمد أولاً، لحماية الكميات والتكلفة.");
            var chequeIds = invoice.ChequeDrafts.Where(x => x.PostedChequeId.HasValue)
                .Select(x => x.PostedChequeId!.Value).ToList();
            var cheques = await _db.Cheques.Where(x => chequeIds.Contains(x.Id) && x.BarnId == barnId)
                .ToListAsync();
            if (cheques.Count != chequeIds.Count || cheques.Any(c => c.Status != "Pending" || c.IsDeleted ||
                c.LinkedCashVoucherId.HasValue || c.LinkedPaymentVoucherId.HasValue ||
                c.RecognitionJournalEntryId.HasValue || c.SettlementJournalEntryId.HasValue || c.ReturnJournalEntryId.HasValue))
                throw new InvalidOperationException("لا يمكن إلغاء الفاتورة بعد تحصيل/صرف/إرجاع أو ربط أحد شيكاتها. راجع التسويات أولاً.");
            var payments = new List<CashVoucher>();
            foreach (int? voucherId in new[] { invoice.CashVoucherId, invoice.BankVoucherId })
                if (voucherId.HasValue)
                {
                    var voucher = await _db.CashVouchers.FirstOrDefaultAsync(v => v.Id == voucherId && v.BarnId == barnId);
                    if (voucher == null || voucher.Status != "Posted" || voucher.ReversalJournalEntryId.HasValue || voucher.PartyId != invoice.PartyId)
                        throw new InvalidOperationException("سند الفاتورة تغير أو تم عكسه. لا يمكن الإلغاء التلقائي.");
                    payments.Add(voucher);
                }
            // A receipt reversal withdraws money. Verify balance with all posted movements;
            // multiple receipts to one account are handled by the aggregate below.
            if (invoice.Type == "Sale")
                foreach (var group in payments.GroupBy(x => x.MoneyAccountId))
                {
                    var account = await _db.MoneyAccounts.AsNoTracking().FirstAsync(m => m.Id == group.Key && m.BarnId == barnId);
                    var balance = await LedgerBalanceAsync(barnId.Value, account.AccountingAccountId);
                    if (balance < group.Sum(x => x.Amount))
                        throw new InvalidOperationException("رصيد الصندوق/البنك لا يسمح بعكس المقبوضات. راجع المحاسب.");
                }
            foreach (var voucher in payments)
            {
                var reversal = await ReverseJournalAsync(voucher.JournalEntryId, barnId.Value,
                    "إلغاء سند الفاتورة " + invoice.InvoiceNumber + ": " + reason.Trim());
                voucher.Status = "Reversed";
                voucher.ReversalJournalEntryId = reversal.Id;
                voucher.ReversedAtUtc = DateTime.UtcNow;
                voucher.ReversalReason = reason.Trim();
            }
            var invoiceReversal = await ReverseJournalAsync(invoice.JournalEntryId.Value, barnId.Value,
                "إلغاء فاتورة " + invoice.InvoiceNumber + ": " + reason.Trim());
            foreach (var cheque in cheques) cheque.Status = "Cancelled";
            invoice.ReversalJournalEntryId = invoiceReversal.Id;
            invoice.Status = "Cancelled";
            invoice.CancelledAtUtc = DateTime.UtcNow;
            invoice.CancelledByUserId = userId;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Success"] = "تم إلغاء الفاتورة وعكس قيودها وسنداتها وإلغاء الشيكات المعلقة.";
        }
        catch (InvalidOperationException ex) { await tx.RollbackAsync(); TempData["Error"] = ex.Message; }
        catch (DbUpdateException) { await tx.RollbackAsync(); TempData["Error"] = "تعذر الإلغاء بسبب تعارض في البيانات."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<JournalEntry> ReverseJournalAsync(int journalId, int barnId, string description)
    {
        var original = await _db.JournalEntries.AsNoTracking().Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.Id == journalId && j.BarnId == barnId && j.Status == "Posted");
        if (original == null || original.Lines.Count == 0)
            throw new InvalidOperationException("القيد الأصلي مفقود أو غير مُرحّل.");
        var reverse = new JournalEntry {
            BarnId = barnId, EntryDate = DateOnly.FromDateTime(DateTime.Today),
            ReferenceNumber = "REV-INV-" + journalId + "-" + Guid.NewGuid().ToString("N")[..8],
            Description = description, Status = "Posted", PostedAt = DateTime.UtcNow,
            Lines = original.Lines.Select(l => new JournalEntryLine {
                AccountingAccountId = l.AccountingAccountId, Debit = l.Credit, Credit = l.Debit
            }).ToList()
        };
        _db.JournalEntries.Add(reverse);
        await _db.SaveChangesAsync();
        return reverse;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        int? barnId = await GetBarnIdAsync();
        string? uid = _users.GetUserId(User);
        if (!barnId.HasValue || string.IsNullOrWhiteSpace(uid)) return Forbid();
        int updated = await _db.Invoices
            .Where(x => x.Id == id && x.BarnId == barnId.Value &&
                        !x.IsDeleted && x.Status == "Draft")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.DeletedAtUtc, DateTime.UtcNow)
                .SetProperty(x => x.DeletedByUserId, uid));
        TempData[updated == 1 ? "Success" : "Error"] = updated == 1
            ? "تم إخفاء مسودة الفاتورة مع الاحتفاظ بسجلها."
            : "الفاتورة غير موجودة أو لا يمكن حذفها.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Invoice?> GetInvoiceAsync(int id, int barnId) =>
        _db.Invoices.Include(x => x.Lines).Include(x => x.ChequeDrafts)
            .FirstOrDefaultAsync(x => x.Id == id && x.BarnId == barnId &&
                                      !x.IsDeleted && x.Status == "Draft");

    private async Task ValidateFormAsync(InvoiceFormViewModel model, int barnId)
    {
        if (model.Type is not ("Sale" or "Purchase"))
        {
            ModelState.AddModelError(nameof(model.Type), "نوع الفاتورة غير صالح.");
            return;
        }
        if (model.InvoiceDate == default)
            ModelState.AddModelError(nameof(model.InvoiceDate), "تاريخ الفاتورة مطلوب.");
        bool validParty = await _db.Parties.AsNoTracking().AnyAsync(p =>
            p.Id == model.PartyId && p.BarnId == barnId && p.IsActive && !p.IsDeleted &&
            (model.Type == "Sale" ? p.IsCustomer : p.IsSupplier));
        if (!validParty)
            ModelState.AddModelError(nameof(model.PartyId), "الجهة غير صالحة لهذا البركس.");
        if (model.ProductionCycleId.HasValue && !await _db.ProductionCycles.AsNoTracking()
                .AnyAsync(c => c.Id == model.ProductionCycleId.Value && c.BarnId == barnId))
            ModelState.AddModelError(nameof(model.ProductionCycleId), "دورة التربية لا تتبع هذا البركس.");

        model.Lines ??= new();
        model.Cheques ??= new();
        if (model.Lines.Count is < 1 or > 30)
            ModelState.AddModelError(nameof(model.Lines), "أدخل بين 1 و30 بنداً.");
        if (model.Cheques.Count > 20)
            ModelState.AddModelError(nameof(model.Cheques), "الحد الأقصى 20 شيكاً للفاتورة.");
        decimal total = 0m;
        foreach (var (line, i) in model.Lines.Select((x, i) => (x, i)))
        {
            if (string.IsNullOrWhiteSpace(line.Description) || line.Description.Length > 200 ||
                string.IsNullOrWhiteSpace(line.Unit) || line.Unit.Length > 25 ||
                line.Quantity <= 0 || line.Quantity > 999999999m ||
                decimal.Round(line.Quantity, 3) != line.Quantity ||
                line.UnitPrice < 0 || line.UnitPrice > 999999999m ||
                decimal.Round(line.UnitPrice, 2) != line.UnitPrice)
                ModelState.AddModelError($"Lines[{i}]", "تأكد من وصف البند ووحدته وكميته وسعره.");
            else total += line.Quantity * line.UnitPrice;
            if (line.IsLiveBirdSale)
            {
                if (model.Type != "Sale" || !model.ProductionCycleId.HasValue ||
                    line.FarmStockItemId.HasValue || line.Unit != "طير" ||
                    line.Quantity <= 0 || decimal.Truncate(line.Quantity) != line.Quantity)
                    ModelState.AddModelError($"Lines[{i}].IsLiveBirdSale",
                        "بيع الدجاج يتطلب دورة تربية وصنف دجاج حي بوحدة طير وكمية صحيحة، دون ربط بالمخزون العام.");
            }
            if (line.FarmStockItemId.HasValue)
            {
                bool exists = await _db.FarmStockItems.AsNoTracking().AnyAsync(x =>
                    x.Id == line.FarmStockItemId.Value && x.BarnId == barnId &&
                    x.IsActive && !x.IsDeleted && x.Unit == line.Unit);
                if (!exists)
                    ModelState.AddModelError($"Lines[{i}].FarmStockItemId",
                        "الصنف المخزني غير صالح أو وحدته لا تطابق وحدة البند.");
            }
        }
        total = decimal.Round(total, 2);
        if (total <= 0 || total > 999999999999m)
            ModelState.AddModelError(nameof(model.Lines), "إجمالي الفاتورة غير صالح.");
        decimal chequesTotal = 0;
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (ch, i) in model.Cheques.Select((x, i) => (x, i)))
        {
            if (string.IsNullOrWhiteSpace(ch.ChequeNumber) || ch.ChequeNumber.Length > 50 ||
                string.IsNullOrWhiteSpace(ch.BankName) || ch.BankName.Length > 120 ||
                ch.Amount <= 0 || decimal.Round(ch.Amount, 2) != ch.Amount ||
                ch.IssueDate == default || ch.DueDate == default || ch.DueDate < ch.IssueDate)
                ModelState.AddModelError($"Cheques[{i}]", "بيانات الشيك غير مكتملة أو غير صالحة.");
            else
            {
                chequesTotal += ch.Amount;
                if (!unique.Add(ch.BankName.Trim() + "|" + ch.ChequeNumber.Trim()))
                    ModelState.AddModelError($"Cheques[{i}]", "هذا الشيك مكرر داخل الفاتورة.");
            }
        }
        if (model.CashPlanned > 0m &&
            !await _db.MoneyAccounts.AsNoTracking().AnyAsync(m => m.Id == model.CashMoneyAccountId && m.BarnId == barnId &&
                m.Kind == "Cash" && m.IsActive && m.AccountingAccount.IsPosting && m.AccountingAccount.IsActive && m.AccountingAccount.BarnId == barnId))
            ModelState.AddModelError(nameof(model.CashMoneyAccountId), "اختر صندوقاً فعالاً داخل البركس.");
        if (model.BankPlanned > 0m &&
            !await _db.MoneyAccounts.AsNoTracking().AnyAsync(m => m.Id == model.BankMoneyAccountId && m.BarnId == barnId &&
                m.Kind == "Bank" && m.IsActive && m.AccountingAccount.IsPosting && m.AccountingAccount.IsActive && m.AccountingAccount.BarnId == barnId))
            ModelState.AddModelError(nameof(model.BankMoneyAccountId), "اختر حساباً بنكياً فعالاً داخل البركس.");
        if (model.CashPlanned < 0 || model.BankPlanned < 0 ||
            decimal.Round(model.CashPlanned, 2) != model.CashPlanned ||
            decimal.Round(model.BankPlanned, 2) != model.BankPlanned ||
            model.CashPlanned + model.BankPlanned + chequesTotal > total)
            ModelState.AddModelError(string.Empty,
                "مجموع النقد والبنك والشيكات لا يجوز أن يتجاوز إجمالي الفاتورة.");
    }

    private static InvoiceLine ToLine(InvoiceLineInputViewModel x) => new()
    {
        FarmStockItemId = x.FarmStockItemId,
        IsLiveBirdSale = x.IsLiveBirdSale,
        Description = x.Description.Trim(), Unit = x.Unit.Trim(),
        Quantity = x.Quantity, UnitPrice = x.UnitPrice
    };
    private static InvoiceChequeDraft ToChequeDraft(InvoiceChequeInputViewModel x) => new()
    {
        ChequeNumber = x.ChequeNumber.Trim(), BankName = x.BankName.Trim(),
        IssueDate = x.IssueDate, DueDate = x.DueDate, Amount = x.Amount
    };
    private static Invoice BuildInvoice(InvoiceFormViewModel m, int barnId, string uid) => new()
    {
        BarnId = barnId,
        Type = m.Type,
        InvoiceNumber = (m.Type == "Sale" ? "SAL-" : "PUR-") +
            DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N")[..12],
        InvoiceDate = m.InvoiceDate, PartyId = m.PartyId,
        ProductionCycleId = m.ProductionCycleId,
        CashPlanned = m.CashPlanned, BankPlanned = m.BankPlanned,
        CashMoneyAccountId = m.CashMoneyAccountId,
        BankMoneyAccountId = m.BankMoneyAccountId,
        Notes = m.Notes?.Trim(), Status = "Draft", CreatedByUserId = uid,
        Lines = m.Lines.Select(ToLine).ToList(),
        ChequeDrafts = m.Cheques.Select(ToChequeDraft).ToList()
    };
}
