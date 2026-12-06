
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class CustomersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CustomersController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    private async Task LoadBarns(CreateCustomerViewModel model)
    {
        model.AvailableBarns = await _db.Barns
            .AsNoTracking()
            .Where(b => b.IsActive &&
                !_db.BarnAssignments.Any(a => a.BarnId == b.Id))
            .OrderBy(b => b.Name)
            .Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = b.Name
            })
            .ToListAsync();
    }


    [HttpGet]
    public async Task<IActionResult> Create(int? barnId)
    {
        var model = new CreateCustomerViewModel();

        await LoadBarns(model);

        if (barnId.HasValue &&
            model.AvailableBarns.Any(
                x => x.Value == barnId.Value.ToString()))
        {
            model.BarnId = barnId.Value;
        }

        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateCustomerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadBarns(model);
            return View(model);
        }

        var barn = await _db.Barns
            .FirstOrDefaultAsync(b =>
                b.Id == model.BarnId && b.IsActive);

        if (barn == null ||
            await _db.BarnAssignments
                .AnyAsync(a => a.BarnId == model.BarnId))
        {
            ModelState.AddModelError(
                nameof(model.BarnId),
                "البركس غير متاح للتعيين");

            await LoadBarns(model);
            return View(model);
        }

        var email = model.Email.Trim();

        if (await _users.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "البريد الإلكتروني مستخدم مسبقاً");

            await LoadBarns(model);
            return View(model);
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = email,
            Email = email
        };

        var result = await _users.CreateAsync(
            user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(
                    string.Empty, error.Description);

            await transaction.RollbackAsync();
            await LoadBarns(model);
            return View(model);
        }

        var roleResult = await _users.AddToRoleAsync(
            user, "Employee");

        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(
                    string.Empty, error.Description);

            await transaction.RollbackAsync();
            await LoadBarns(model);
            return View(model);
        }

        _db.BarnAssignments.Add(new BarnAssignment
        {
            BarnId = barn.Id,
            UserId = user.Id
        });

        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "تعذر إنشاء الحساب أو ربطه بالبركس");

            await LoadBarns(model);
            return View(model);
        }

        TempData["Success"] =
            "تم إنشاء حساب الزبون وربطه بالبركس بنجاح";

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customers = await _db.BarnAssignments
            .AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.Barn)
            .OrderBy(a => a.Barn.Name)
            .Select(a => new CustomerListViewModel
            {
                UserId = a.UserId,
                FullName = a.User.FullName,
                Email = a.User.Email ?? "",
                BarnId = a.BarnId,
                BarnName = a.Barn.Name,
                IsLocked = a.User.LockoutEnd != null &&
                    a.User.LockoutEnd > DateTimeOffset.UtcNow
            })
            .ToListAsync();

        return View(customers);
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string userId)
    {
        var user = await _users.FindByIdAsync(userId);

        if (user == null ||
            !await _users.IsInRoleAsync(user, "Employee") ||
            !await _db.BarnAssignments
                .AnyAsync(a => a.UserId == userId))
        {
            return NotFound();
        }

        return View(new AdminResetPasswordViewModel
        {
            UserId = user.Id,
            CustomerName = user.FullName
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        AdminResetPasswordViewModel model)
    {
        var user = await _users.FindByIdAsync(model.UserId);

        if (user == null ||
            !await _users.IsInRoleAsync(user, "Employee") ||
            !await _db.BarnAssignments
                .AnyAsync(a => a.UserId == model.UserId))
        {
            return NotFound();
        }

        model.CustomerName = user.FullName;

        if (!ModelState.IsValid)
            return View(model);

        // إنشاء رمز داخلي لإعادة تعيين كلمة المرور
        var token = await _users
            .GeneratePasswordResetTokenAsync(user);

        var result = await _users.ResetPasswordAsync(
            user, token, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            return View(model);
        }

        TempData["Success"] =
            "تم تغيير كلمة مرور الزبون بنجاح";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string userId)
    {
        var user = await _users.FindByIdAsync(userId);

        // حماية حساب المدير من الحذف
        if (user == null ||
            !await _users.IsInRoleAsync(user, "Employee") ||
            await _users.IsInRoleAsync(user, "SuperAdmin"))
        {
            return NotFound();
        }

        var assignment = await _db.BarnAssignments
            .SingleOrDefaultAsync(a => a.UserId == userId);

        if (assignment == null)
            return NotFound();

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            // فك ارتباط الزبون بالبركس
            _db.BarnAssignments.Remove(assignment);
            await _db.SaveChangesAsync();

            // حذف حساب Identity
            var result = await _users.DeleteAsync(user);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();

                TempData["Error"] = string.Join("; ",
                    result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();

            TempData["Success"] =
                "تم حذف الحساب وإتاحة البركس لزبون جديد";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            TempData["Error"] =
                "تعذر حذف الحساب لوجود بيانات مرتبطة به. لم يتم حذف التعيين.";
        }

        return RedirectToAction(nameof(Index));
    }


}
