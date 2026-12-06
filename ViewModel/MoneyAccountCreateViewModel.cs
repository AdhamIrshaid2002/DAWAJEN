using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class MoneyAccountCreateViewModel : IValidatableObject
{
    [Required(ErrorMessage = "اسم الصندوق أو الحساب مطلوب")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Cash|Bank)$")]
    public string Kind { get; set; } = "Cash";

    [Range(1, int.MaxValue)]
    public int AccountingAccountId { get; set; }

    [StringLength(120)]
    public string? BankName { get; set; }

    [StringLength(100)]
    public string? BankAccountNumber { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext context)
    {
        if (Kind == "Bank" &&
            string.IsNullOrWhiteSpace(BankName))
        {
            yield return new ValidationResult(
                "اسم البنك مطلوب",
                new[] { nameof(BankName) });
        }
    }
}
