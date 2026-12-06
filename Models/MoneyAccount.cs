using System;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class MoneyAccount
{
    public int Id { get; set; }

    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Cash = صندوق نقدي
    // Bank = حساب بنكي
    [Required]
    [MaxLength(10)]
    public string Kind { get; set; } = "Cash";

    public int AccountingAccountId { get; set; }

    public AccountingAccount AccountingAccount { get; set; }
        = null!;

    [MaxLength(120)]
    public string? BankName { get; set; }

    [MaxLength(100)]
    public string? BankAccountNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
