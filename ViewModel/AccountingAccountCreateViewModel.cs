using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class AccountingAccountCreateViewModel
{
    [Required(ErrorMessage = "اختر الحساب الأب")]
    [Range(1, int.MaxValue,
        ErrorMessage = "اختر الحساب الأب")]
    [Display(Name = "الحساب الأب")]
    public int ParentId { get; set; }

    [Required(ErrorMessage = "رقم الحساب مطلوب")]
    [RegularExpression(@"^[0-9]{4,12}$",
        ErrorMessage = "رقم الحساب يجب أن يكون من 4 إلى 12 رقماً")]
    [Display(Name = "رقم الحساب")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "اسم الحساب مطلوب")]
    [StringLength(150)]
    [Display(Name = "اسم الحساب")]
    public string Name { get; set; } = string.Empty;

    public List<SelectListItem> ParentAccounts { get; set; }
        = new();
}
