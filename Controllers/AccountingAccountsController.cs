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
public class AccountingAccountsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AccountingAccountsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    // الحصول على بركس الزبون من حسابه
    private async Task<Barn?> GetCurrentBarnAsync()
    {
        var userId = _users.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
            return null;

        return await _db.BarnAssignments
            .AsNoTracking()
            .Where(a =>
                a.UserId == userId &&
                a.Barn.IsActive)
            .Select(a => a.Barn)
            .SingleOrDefaultAsync();
    }

    // عرض الحسابات الرئيسية أو فروع حساب معين
    [HttpGet]
    public async Task<IActionResult> Index(int? parentId)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        // نحضر حسابات هذا البركس فقط
        var allAccounts = await _db.AccountingAccounts
            .AsNoTracking()
            .Where(a => a.BarnId == barn.Id)
            .OrderBy(a => a.Code)
            .ToListAsync();

        AccountingAccount? parent = null;

        if (parentId.HasValue)
        {
            parent = allAccounts.FirstOrDefault(a =>
                a.Id == parentId.Value);

            if (parent == null)
                return NotFound();

            // الحساب النهائي تفتح له التفاصيل
            if (parent.IsPosting)
            {
                return RedirectToAction(
                    nameof(Details),
                    new { id = parent.Id });
            }
        }

        var accounts = allAccounts
            .Where(a => a.ParentId == parentId)
            .ToList();

        // بناء مسار التنقل للأعلى
        var breadcrumbs = new List<AccountingAccount>();
        var visited = new HashSet<int>();
        var current = parent;

        while (current != null && visited.Add(current.Id))
        {
            breadcrumbs.Add(current);

            current = current.ParentId.HasValue
                ? allAccounts.FirstOrDefault(a =>
                    a.Id == current.ParentId.Value)
                : null;
        }

        breadcrumbs.Reverse();

        ViewBag.BarnName = barn.Name;
        ViewBag.ParentId = parentId;
        ViewBag.ParentName = parent?.Name;
        ViewBag.ParentParentId = parent?.ParentId;
        ViewBag.Breadcrumbs = breadcrumbs;

        // الأعداد تخص المستوى الحالي
        ViewBag.FolderCount = accounts.Count(a => !a.IsPosting);
        ViewBag.AccountCount = accounts.Count(a => a.IsPosting);

        return View(accounts);
    }

    // تفاصيل الحساب النهائي
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        var account = await _db.AccountingAccounts
            .AsNoTracking()
            .Include(a => a.Parent)
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.BarnId == barn.Id);

        if (account == null)
            return NotFound();

        if (!account.IsPosting)
        {
            return RedirectToAction(
                nameof(Index),
                new { parentId = account.Id });
        }

        ViewBag.BarnName = barn.Name;

        return View(account);
    }

    // تعبئة قائمة الحسابات التجميعية
    private async Task FillParentsAsync(
        AccountingAccountCreateViewModel model,
        int barnId)
    {
        model.ParentAccounts = await _db.AccountingAccounts
            .AsNoTracking()
            .Where(a =>
                a.BarnId == barnId &&
                a.IsActive &&
                !a.IsPosting)
            .OrderBy(a => a.Code)
            .Select(a => new SelectListItem
            {
                Value = a.Id.ToString(),
                Text = a.Code + " - " + a.Name
            })
            .ToListAsync();
    }

    // إضافة حساب فرعي
    [HttpGet]
    public async Task<IActionResult> Create(int? parentId)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        var model = new AccountingAccountCreateViewModel();

        if (parentId.HasValue)
        {
            var validParent = await _db.AccountingAccounts
                .AnyAsync(a =>
                    a.Id == parentId.Value &&
                    a.BarnId == barn.Id &&
                    a.IsActive &&
                    !a.IsPosting);

            if (!validParent)
                return NotFound();

            model.ParentId = parentId.Value;
        }

        await FillParentsAsync(model, barn.Id);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        AccountingAccountCreateViewModel model)
    {
        var barn = await GetCurrentBarnAsync();

        if (barn == null)
            return Forbid();

        if (ModelState.IsValid)
        {
            var parent = await _db.AccountingAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == model.ParentId &&
                    a.BarnId == barn.Id &&
                    a.IsActive &&
                    !a.IsPosting);

            if (parent == null)
            {
                ModelState.AddModelError(
                    nameof(model.ParentId),
                    "الحساب الأب غير صحيح");
            }
            else
            {
                var code = model.Code.Trim();

                bool exists = await _db.AccountingAccounts
                    .AnyAsync(a =>
                        a.BarnId == barn.Id &&
                        a.Code == code);

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.Code),
                        "رقم الحساب موجود مسبقاً");
                }
                else
                {
                    var account = new AccountingAccount
                    {
                        BarnId = barn.Id,
                        ParentId = parent.Id,
                        Code = code,
                        Name = model.Name.Trim(),
                        AccountType = parent.AccountType,
                        IsPosting = true,
                        IsActive = true
                    };

                    _db.AccountingAccounts.Add(account);

                    try
                    {
                        await _db.SaveChangesAsync();

                        TempData["Success"] =
                            "تمت إضافة الحساب بنجاح";

                        return RedirectToAction(
                            nameof(Index),
                            new { parentId = parent.Id });
                    }
                    catch (DbUpdateException)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "تعذر حفظ الحساب. تأكد من عدم تكرار الرقم.");
                    }
                }
            }
        }

        await FillParentsAsync(model, barn.Id);

        return View(model);
    }
}

