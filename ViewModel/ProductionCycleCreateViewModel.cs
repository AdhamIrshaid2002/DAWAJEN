
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class ProductionCycleCreateViewModel
{
    [Required(ErrorMessage = "اسم الدورة مطلوب")]
    [StringLength(150)]
    [Display(Name = "اسم الدورة")]
    public string CycleName { get; set; } = string.Empty;

    [Required(ErrorMessage = "تاريخ بداية الدورة مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "تاريخ بداية الدورة")]
    public DateOnly StartDate { get; set; }
        = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, int.MaxValue,
        ErrorMessage = "عدد الصيصان يجب أن يكون أكبر من صفر")]
    [Display(Name = "عدد الصيصان المستلمة")]
    public int InitialChickCount { get; set; }

    [Range(typeof(decimal), "0", "999999999",
        ErrorMessage = "السعر غير صحيح")]
    [Display(Name = "سعر شراء الصوص الواحد")]
    public decimal ChickPurchasePrice { get; set; }

    [StringLength(100)]
    [Display(Name = "سلالة الدجاج")]
    public string? Breed { get; set; }
}
