
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class PartyFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اسم المورد أو العميل مطلوب")]
    [StringLength(150)]
    [Display(Name = "اسم المورد أو العميل")]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "اسم الشركة")]
    public string? CompanyName { get; set; }

    [StringLength(30)]
    [Display(Name = "رقم الهاتف")]
    public string? Phone { get; set; }

    [StringLength(30)]
    [Display(Name = "رقم هاتف إضافي")]
    public string? AlternativePhone { get; set; }

    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
    [StringLength(150)]
    [Display(Name = "البريد الإلكتروني")]
    public string? Email { get; set; }

    [StringLength(250)]
    [Display(Name = "العنوان")]
    public string? Address { get; set; }

    [StringLength(50)]
    [Display(Name = "الرقم الضريبي")]
    public string? TaxNumber { get; set; }

    [Display(Name = "مورد")]
    public bool IsSupplier { get; set; }

    [Display(Name = "عميل")]
    public bool IsCustomer { get; set; }

    [Range(0, 999999999,
        ErrorMessage = "حد الائتمان لا يمكن أن يكون سالباً")]
    [Display(Name = "حد الائتمان")]
    public decimal CreditLimit { get; set; }

    [StringLength(1000)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "حساب فعال")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (!IsSupplier && !IsCustomer)
        {
            yield return new ValidationResult(
                "يجب تحديد مورد أو عميل على الأقل",
                new[]
                {
                    nameof(IsSupplier),
                    nameof(IsCustomer)
                });
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            yield return new ValidationResult(
                "اسم المورد أو العميل مطلوب",
                new[] { nameof(Name) });
        }
    }
}
