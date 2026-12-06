using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dawajen.Data;
using Dawajen.Models;
using Dawajen.ViewModels;
using Dawajen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Controllers;

[Authorize(Roles="Employee")]
public class FarmOperationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public FarmOperationsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    { _db=db; _users=users; }

    private async Task<int?> BarnIdAsync()
    {
        string? uid=_users.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return null;
        return await _db.BarnAssignments.AsNoTracking()
            .Where(x=>x.UserId==uid && x.Barn.IsActive)
            .Select(x=>(int?)x.BarnId).SingleOrDefaultAsync();
    }
    private async Task OptionsAsync(int barnId)
    {
        ViewBag.Items = await _db.FarmStockItems.AsNoTracking()
            .Where(x=>x.BarnId==barnId && !x.IsDeleted && x.IsActive)
            .OrderBy(x=>x.Name)
            .Select(x=>new SelectListItem(x.Name+" ("+x.Unit+")",x.Id.ToString())).ToListAsync();
        ViewBag.Cycles = await _db.ProductionCycles.AsNoTracking()
            .Where(x=>x.BarnId==barnId).OrderByDescending(x=>x.Id)
            .Select(x=>new SelectListItem(x.CycleName,x.Id.ToString())).ToListAsync();
        // Option values correspond to InvoiceLine IDs, not invoice IDs.
        ViewBag.InvoiceLines = await _db.InvoiceLines.AsNoTracking()
            .Where(x=>x.Invoice.BarnId==barnId && x.Invoice.Status=="Posted" && !x.Invoice.IsDeleted)
            .OrderByDescending(x=>x.InvoiceId).Take(300)
            .Select(x=>new SelectListItem(x.Invoice.InvoiceNumber+" — "+x.Description+" — "+x.Quantity+" "+x.Unit,x.Id.ToString()))
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int? barn=await BarnIdAsync(); if (barn==null) return Forbid();
        var items=await _db.FarmStockItems.AsNoTracking().Where(x=>x.BarnId==barn && !x.IsDeleted)
            .OrderBy(x=>x.Category).ThenBy(x=>x.Name).ToListAsync();
        ViewBag.LowCount=items.Count(x=>x.IsActive && x.QuantityOnHand <= x.MinimumQuantity);
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Item(int? id)
    {
        int? barn=await BarnIdAsync(); if(barn==null) return Forbid();
        var m=new StockItemForm();
        if (id.HasValue)
        {
            var item=await _db.FarmStockItems.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id && x.BarnId==barn && !x.IsDeleted);
            if(item==null)return NotFound();
            m=new StockItemForm { Id=item.Id,Code=item.Code,Name=item.Name,Category=item.Category,Unit=item.Unit,MinimumQuantity=item.MinimumQuantity };
        }
        return View(m);
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Item(StockItemForm form)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        if (form.Category is not ("Feed" or "Medicine" or "Chicks" or "Supplies" or "Other"))
            ModelState.AddModelError(nameof(form.Category),"تصنيف غير صالح.");
        form.Code=form.Code?.Trim()??""; form.Name=form.Name?.Trim()??""; form.Unit=form.Unit?.Trim()??"";
        if (await _db.FarmStockItems.AnyAsync(x=>x.BarnId==barn && !x.IsDeleted && x.Id!=form.Id && x.Code==form.Code))
            ModelState.AddModelError(nameof(form.Code),"الرمز موجود مسبقاً في هذا البركس.");
        if(!ModelState.IsValid)return View(form);
        FarmStockItem item;
        if(form.Id==0) { item=new FarmStockItem { BarnId=barn.Value };_db.FarmStockItems.Add(item); }
        else
        {
            item=await _db.FarmStockItems.FirstOrDefaultAsync(x=>x.Id==form.Id && x.BarnId==barn && !x.IsDeleted)
                ?? throw new InvalidOperationException("الصنف غير موجود.");
            bool hasMoves=await _db.FarmStockMovements.AnyAsync(x=>x.BarnId==barn && x.FarmStockItemId==item.Id);
            if(hasMoves && item.Unit!=form.Unit) {ModelState.AddModelError(nameof(form.Unit),"لا يمكن تغيير الوحدة بعد تسجيل حركات مخزون.");return View(form);}
        }
        item.Code=form.Code;item.Name=form.Name;item.Category=form.Category;item.Unit=form.Unit;item.MinimumQuantity=form.MinimumQuantity;
        try { await _db.SaveChangesAsync(); TempData["Success"]="تم حفظ الصنف."; }
        catch(DbUpdateException){TempData["Error"]="تعذر الحفظ؛ تحقق من الرمز والبيانات.";return View(form);}
        return RedirectToAction(nameof(Index));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(int id)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        var item=await _db.FarmStockItems.FirstOrDefaultAsync(x=>x.Id==id&&x.BarnId==barn&&!x.IsDeleted);
        if(item==null)return NotFound();
        if(item.QuantityOnHand!=0 || await _db.FarmStockMovements.AnyAsync(x=>x.BarnId==barn && x.FarmStockItemId==id))
        {TempData["Error"]="لا يمكن حذف صنف له حركة مخزون؛ يمكنك إيقافه من التعديل لاحقاً.";return RedirectToAction(nameof(Index));}
        item.IsDeleted=true;await _db.SaveChangesAsync();TempData["Success"]="تم إخفاء الصنف الفارغ.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Movement()
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        await OptionsAsync(barn.Value);
        return View(new StockMovementForm());
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Movement(StockMovementForm form)
    {
        int? barn=await BarnIdAsync();string? uid=_users.GetUserId(User);
        if(barn==null||uid==null)return Forbid();
        if (form.Kind is not ("Receipt" or "Issue"))ModelState.AddModelError(nameof(form.Kind),"نوع الحركة غير صالح.");
        if (form.MovementDate==default)ModelState.AddModelError(nameof(form.MovementDate),"تاريخ الحركة مطلوب.");
        if (decimal.Round(form.Quantity,3)!=form.Quantity || decimal.Round(form.UnitCost,4)!=form.UnitCost)
            ModelState.AddModelError(string.Empty,"الكمية حتى 3 منازل والتكلفة حتى 4 منازل.");
        if(!ModelState.IsValid){await OptionsAsync(barn.Value);return View(form);}
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            await FinancialLockService.LockBarnAsync(_db,barn.Value);
            var item=await _db.FarmStockItems.FirstOrDefaultAsync(x=>x.Id==form.StockItemId && x.BarnId==barn && x.IsActive && !x.IsDeleted);
            if(item==null)throw new InvalidOperationException("الصنف غير تابع لهذا البركس أو موقوف.");
            if (form.ProductionCycleId.HasValue && !await _db.ProductionCycles.AnyAsync(x=>x.Id==form.ProductionCycleId && x.BarnId==barn))
                throw new InvalidOperationException("دورة التربية غير صالحة.");
            InvoiceLine? linked=null;
            if(form.InvoiceLineId.HasValue)
            {
                linked=await _db.InvoiceLines.Include(x=>x.Invoice).FirstOrDefaultAsync(x=>x.Id==form.InvoiceLineId && x.Invoice.BarnId==barn && x.Invoice.Status=="Posted" && !x.Invoice.IsDeleted);
                if(linked==null)throw new InvalidOperationException("بند الفاتورة غير صالح أو الفاتورة غير مُرحّلة.");
                if(linked.Invoice.Type != (form.Kind=="Receipt"?"Purchase":"Sale"))
                    throw new InvalidOperationException("الاستلام يرتبط بمشتريات والصرف المرتبط بالفواتير يرتبط بالمبيعات.");
                if(linked.Unit!=item.Unit || linked.Quantity!=form.Quantity)
                    throw new InvalidOperationException("يجب مطابقة وحدة وكمية بند الفاتورة كاملاً. قسّم البنود بالفاتورة إذا لزم.");
                if(await _db.FarmStockMovements.AnyAsync(x=>x.InvoiceLineId==linked.Id))
                    throw new InvalidOperationException("بند الفاتورة مستخدم في حركة مخزون أخرى.");
                if(form.Kind=="Receipt" && form.UnitCost!=linked.UnitPrice)
                    throw new InvalidOperationException("تكلفة الاستلام يجب أن تساوي سعر بند فاتورة الشراء.");
            }
            decimal actualCost=form.Kind=="Issue" ? item.AverageUnitCost : form.UnitCost;
            if(form.Kind=="Receipt")
            {
                decimal newQty=item.QuantityOnHand+form.Quantity;
                item.AverageUnitCost=newQty==0?0:decimal.Round(
                    (item.QuantityOnHand*item.AverageUnitCost+form.Quantity*actualCost)/newQty,4,MidpointRounding.AwayFromZero);
                item.QuantityOnHand=newQty;
            }
            else
            {
                if(item.QuantityOnHand<form.Quantity)throw new InvalidOperationException("الكمية المطلوبة أكبر من الرصيد المتاح.");
                item.QuantityOnHand-=form.Quantity;
                if(item.QuantityOnHand==0)item.AverageUnitCost=0;
            }
            _db.FarmStockMovements.Add(new FarmStockMovement {
                BarnId=barn.Value,FarmStockItemId=item.Id,Kind=form.Kind,MovementDate=form.MovementDate,
                Quantity=form.Quantity,UnitCost=actualCost,ProductionCycleId=form.ProductionCycleId,
                InvoiceLineId=form.InvoiceLineId,Description=form.Description.Trim(),CreatedByUserId=uid });
            await _db.SaveChangesAsync();await tx.CommitAsync();
            TempData["Success"]="تم حفظ حركة المخزون. الحركة تشغيلية ولا تُرحّل قيداً محاسبياً إضافياً.";
            return RedirectToAction(nameof(Movements));
        }
        catch(InvalidOperationException ex){TempData["Error"]=ex.Message;}
        catch(DbUpdateException){TempData["Error"]="تعارض أو تكرار في حركة المخزون. لم يتم تسجيل الحركة.";}
        await OptionsAsync(barn.Value);return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Movements()
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        return View(await _db.FarmStockMovements.AsNoTracking().Include(x=>x.FarmStockItem)
            .Where(x=>x.BarnId==barn).OrderByDescending(x=>x.Id).Take(300).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Growth(int? id)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        await OptionsAsync(barn.Value);
        var model=new GrowthForm();
        if(id.HasValue)
        {
            var record=await _db.FarmGrowthRecords.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id && x.BarnId==barn && !x.IsDeleted);
            if(record==null)return NotFound();
            model=new GrowthForm{Id=record.Id,ProductionCycleId=record.ProductionCycleId,RecordDate=record.RecordDate,AverageWeightKg=record.AverageWeightKg,FeedUsedKg=record.FeedUsedKg,SampleSize=record.SampleSize,Notes=record.Notes};
        }
        return View(model);
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Growth(GrowthForm form)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        if(!await _db.ProductionCycles.AnyAsync(x=>x.Id==form.ProductionCycleId && x.BarnId==barn))
            ModelState.AddModelError(nameof(form.ProductionCycleId),"دورة غير صالحة.");
        if(form.RecordDate==default)ModelState.AddModelError(nameof(form.RecordDate),"التاريخ مطلوب.");
        if(decimal.Round(form.AverageWeightKg,3)!=form.AverageWeightKg || decimal.Round(form.FeedUsedKg,3)!=form.FeedUsedKg)
            ModelState.AddModelError(string.Empty,"أقصى دقة 3 منازل عشرية.");
        if(await _db.FarmGrowthRecords.AnyAsync(x=>x.BarnId==barn && x.ProductionCycleId==form.ProductionCycleId && x.RecordDate==form.RecordDate && !x.IsDeleted && x.Id!=form.Id))
            ModelState.AddModelError(nameof(form.RecordDate),"يوجد قياس لهذه الدورة في نفس اليوم.");
        if(!ModelState.IsValid){await OptionsAsync(barn.Value);return View(form);}
        FarmGrowthRecord record;
        if(form.Id==0){record=new FarmGrowthRecord{BarnId=barn.Value};_db.FarmGrowthRecords.Add(record);}
        else
        {
            record=await _db.FarmGrowthRecords.FirstOrDefaultAsync(x=>x.Id==form.Id && x.BarnId==barn && !x.IsDeleted)
                ?? throw new InvalidOperationException("القياس غير موجود.");
        }
        record.ProductionCycleId=form.ProductionCycleId;record.RecordDate=form.RecordDate;
        record.AverageWeightKg=form.AverageWeightKg;record.FeedUsedKg=form.FeedUsedKg;record.SampleSize=form.SampleSize;record.Notes=form.Notes?.Trim();
        try{await _db.SaveChangesAsync();TempData["Success"]="تم حفظ قياس النمو.";}
        catch(DbUpdateException){TempData["Error"]="تعذر الحفظ؛ التاريخ قد يكون مكرراً.";return View(form);}
        return RedirectToAction(nameof(GrowthHistory));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGrowth(int id)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        var record=await _db.FarmGrowthRecords.FirstOrDefaultAsync(x=>x.Id==id && x.BarnId==barn && !x.IsDeleted);
        if(record==null)return NotFound();
        record.IsDeleted=true;await _db.SaveChangesAsync();TempData["Success"]="تم إخفاء القياس.";
        return RedirectToAction(nameof(GrowthHistory));
    }

    [HttpGet]
    public async Task<IActionResult> GrowthHistory()
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        return View(await _db.FarmGrowthRecords.AsNoTracking().Include(x=>x.ProductionCycle)
            .Where(x=>x.BarnId==barn && !x.IsDeleted).OrderByDescending(x=>x.RecordDate)
            .ThenByDescending(x=>x.Id).Take(300).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Reports(int? cycleId)
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        if(cycleId.HasValue && !await _db.ProductionCycles.AnyAsync(x=>x.Id==cycleId && x.BarnId==barn))return NotFound();
        var invoices=await _db.Invoices.AsNoTracking().Include(x=>x.Lines)
            .Where(x=>x.BarnId==barn && x.Status=="Posted" && !x.IsDeleted && (!cycleId.HasValue || x.ProductionCycleId==cycleId))
            .ToListAsync();
        var moves=await _db.FarmStockMovements.AsNoTracking().Include(x=>x.FarmStockItem)
            .Where(x=>x.BarnId==barn && (!cycleId.HasValue || x.ProductionCycleId==cycleId)).ToListAsync();
        var growth=await _db.FarmGrowthRecords.AsNoTracking().Include(x=>x.ProductionCycle)
            .Where(x=>x.BarnId==barn && !x.IsDeleted && (!cycleId.HasValue || x.ProductionCycleId==cycleId))
            .OrderBy(x=>x.RecordDate).ToListAsync();
        ViewBag.CycleId=cycleId;
        ViewBag.Cycles=await _db.ProductionCycles.AsNoTracking().Where(x=>x.BarnId==barn)
            .OrderByDescending(x=>x.Id).Select(x=>new SelectListItem(x.CycleName,x.Id.ToString())).ToListAsync();
        ViewBag.Sales=invoices.Where(x=>x.Type=="Sale").Sum(x=>x.Total);
        ViewBag.Purchases=invoices.Where(x=>x.Type=="Purchase").Sum(x=>x.Total);
        ViewBag.ConsumedCost=moves.Where(x=>x.Kind=="Issue").Sum(x=>x.Quantity*x.UnitCost);
        var allocations=await _db.FarmCycleExpenses.AsNoTracking().Include(x=>x.InvoiceLine).ThenInclude(x=>x.Invoice)
            .Where(x=>x.BarnId==barn && !x.IsDeleted && (!cycleId.HasValue || x.ProductionCycleId==cycleId)
                && x.InvoiceLine.Invoice.Status=="Posted" && !x.InvoiceLine.Invoice.IsDeleted)
            .ToListAsync();
        ViewBag.ExpenseGroups=allocations.GroupBy(x=>x.Category)
            .Select(g=>new KeyValuePair<string,decimal>(g.Key,g.Sum(x=>x.InvoiceLine.Quantity*x.InvoiceLine.UnitPrice)))
            .OrderBy(x=>x.Key).ToList();
        ViewBag.Growth=growth;
        ViewBag.RecentMovements=moves.OrderByDescending(x=>x.Id).Take(30).ToList();
        ViewBag.InvoiceCount=invoices.Count;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Alerts()
    {
        int? barn=await BarnIdAsync();if(barn==null)return Forbid();
        ViewBag.Low=await _db.FarmStockItems.AsNoTracking().Where(x=>x.BarnId==barn && x.IsActive && !x.IsDeleted && x.QuantityOnHand<=x.MinimumQuantity).OrderBy(x=>x.Name).ToListAsync();
        var today=DateOnly.FromDateTime(DateTime.Today);
        ViewBag.Due=await _db.Cheques.AsNoTracking().Where(x=>x.BarnId==barn && !x.IsDeleted && (x.Status=="Pending" || x.Status=="Deposited") && x.DueDate<=today.AddDays(7))
            .OrderBy(x=>x.DueDate).Take(100).ToListAsync();
        ViewBag.OpenDrafts=await _db.Invoices.AsNoTracking().CountAsync(x=>x.BarnId==barn && x.Status=="Draft" && !x.IsDeleted);
        return View();
    }
}
