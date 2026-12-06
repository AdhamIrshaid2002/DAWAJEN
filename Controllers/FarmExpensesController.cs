using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace Dawajen.Controllers;
[Authorize(Roles="Employee")]
public class FarmExpensesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public FarmExpensesController(ApplicationDbContext db,UserManager<ApplicationUser> users){_db=db;_users=users;}
    private async Task<int?> BarnAsync()
    {
        var uid=_users.GetUserId(User);if(string.IsNullOrEmpty(uid))return null;
        return await _db.BarnAssignments.AsNoTracking().Where(x=>x.UserId==uid&&x.Barn.IsActive)
            .Select(x=>(int?)x.BarnId).SingleOrDefaultAsync();
    }
    private async Task OptionsAsync(int barn)
    {
        ViewBag.Cycles=await _db.ProductionCycles.AsNoTracking().Where(x=>x.BarnId==barn)
            .OrderByDescending(x=>x.Id).Select(x=>new SelectListItem(x.CycleName,x.Id.ToString())).ToListAsync();
        ViewBag.Lines=await _db.InvoiceLines.AsNoTracking()
            .Where(x=>x.Invoice.BarnId==barn&&x.Invoice.Type=="Purchase"&&x.Invoice.Status=="Posted"&&!x.Invoice.IsDeleted)
            .OrderByDescending(x=>x.InvoiceId).Take(300)
            .Select(x=>new SelectListItem(x.Invoice.InvoiceNumber+" | "+x.Description+" | "+x.Quantity+" × "+x.UnitPrice,x.Id.ToString()))
            .ToListAsync();
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var barn=await BarnAsync();if(barn==null)return Forbid();
        var records=await _db.FarmCycleExpenses.AsNoTracking().Include(x=>x.ProductionCycle)
            .Include(x=>x.InvoiceLine).ThenInclude(x=>x.Invoice)
            .Where(x=>x.BarnId==barn&&!x.IsDeleted).OrderByDescending(x=>x.Id).Take(300).ToListAsync();
        return View(records);
    }
    [HttpGet]
    public async Task<IActionResult> Form(int? id)
    {
        var barn=await BarnAsync();if(barn==null)return Forbid();
        var form=new FarmExpenseForm();
        if(id.HasValue)
        {
            var x=await _db.FarmCycleExpenses.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id&&x.BarnId==barn&&!x.IsDeleted);
            if(x==null)return NotFound();
            form=new FarmExpenseForm{Id=x.Id,ProductionCycleId=x.ProductionCycleId,InvoiceLineId=x.InvoiceLineId,Category=x.Category,Notes=x.Notes};
        }
        await OptionsAsync(barn.Value);return View(form);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Form(FarmExpenseForm form)
    {
        var barn=await BarnAsync();if(barn==null)return Forbid();
        if(form.Category is not ("Feed" or "Medicine" or "Energy" or "Labor" or "Chicks" or "Other"))
            ModelState.AddModelError(nameof(form.Category),"فئة غير صالحة.");
        if(!await _db.ProductionCycles.AnyAsync(x=>x.BarnId==barn&&x.Id==form.ProductionCycleId))
            ModelState.AddModelError(nameof(form.ProductionCycleId),"الدورة لا تتبع البركس.");
        if(!await _db.InvoiceLines.AnyAsync(x=>x.Id==form.InvoiceLineId&&x.Invoice.BarnId==barn&&x.Invoice.Type=="Purchase"&&x.Invoice.Status=="Posted"&&!x.Invoice.IsDeleted))
            ModelState.AddModelError(nameof(form.InvoiceLineId),"بند مشتريات غير صالح.");
        if(await _db.FarmCycleExpenses.AnyAsync(x=>x.BarnId==barn&&!x.IsDeleted&&x.InvoiceLineId==form.InvoiceLineId&&x.Id!=form.Id))
            ModelState.AddModelError(nameof(form.InvoiceLineId),"هذا البند مصنف مسبقاً ضمن مصروفات دورة أخرى.");
        if(!ModelState.IsValid){await OptionsAsync(barn.Value);return View(form);}
        FarmCycleExpense entry;
        if(form.Id==0){entry=new FarmCycleExpense{BarnId=barn.Value};_db.FarmCycleExpenses.Add(entry);}
        else
        {
            entry=await _db.FarmCycleExpenses.FirstOrDefaultAsync(x=>x.Id==form.Id&&x.BarnId==barn&&!x.IsDeleted);
            if(entry==null)return NotFound();
        }
        entry.ProductionCycleId=form.ProductionCycleId;entry.InvoiceLineId=form.InvoiceLineId;
        entry.Category=form.Category;entry.Notes=form.Notes?.Trim();
        try{await _db.SaveChangesAsync();TempData["Success"]="تم تصنيف بند المصروف دون إنشاء قيد جديد.";}
        catch(DbUpdateException){TempData["Error"]="تعذر الحفظ، تحقق من عدم استخدام البند مرة أخرى.";await OptionsAsync(barn.Value);return View(form);}
        return RedirectToAction(nameof(Index));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var barn=await BarnAsync();if(barn==null)return Forbid();
        var entry=await _db.FarmCycleExpenses.FirstOrDefaultAsync(x=>x.Id==id&&x.BarnId==barn&&!x.IsDeleted);
        if(entry==null)return NotFound();entry.IsDeleted=true;await _db.SaveChangesAsync();
        TempData["Success"]="تم إخفاء التصنيف فقط؛ فاتورة الشراء وقيدها لم يتغيرا.";
        return RedirectToAction(nameof(Index));
    }
}
