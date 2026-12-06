
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class AccountingAccount
{
    public int Id { get; set; }

    // كل حساب مرتبط ببركس واحد
    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

    // الحساب الأب
    public int? ParentId { get; set; }
    public AccountingAccount? Parent { get; set; }

    public ICollection<AccountingAccount> Children { get; set; }
        = new List<AccountingAccount>();

    [Required]
    [MaxLength(12)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    // Asset, Liability, Equity, Revenue, Cost, Expense
    [Required]
    [MaxLength(20)]
    public string AccountType { get; set; } = string.Empty;

    // هل يسمح بترحيل القيود على الحساب؟
    public bool IsPosting { get; set; }

    public bool IsActive { get; set; } = true;
}
