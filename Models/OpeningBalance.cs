
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class OpeningBalance
{
	public int Id { get; set; }

	// البركس التابع له الرصيد
	public int BarnId { get; set; }
	public Barn Barn { get; set; } = null!;

	// الصندوق أو الحساب البنكي
	public int MoneyAccountId { get; set; }
	public MoneyAccount MoneyAccount { get; set; } = null!;

	// الحساب المحاسبي المقابل
	public int CounterAccountingAccountId { get; set; }

	public AccountingAccount CounterAccountingAccount
	{ get; set; } = null!;

	// تاريخ الرصيد الافتتاحي
	public DateOnly OpeningDate { get; set; }

	// قيمة الرصيد
	[Range(typeof(decimal), "0.01", "9999999999999999.99")]
	public decimal Amount { get; set; }

	// البيان
	[Required]
	[MaxLength(500)]
	public string Description { get; set; } = string.Empty;

	// القيد المحاسبي الناتج
	public int JournalEntryId { get; set; }
	public JournalEntry JournalEntry { get; set; } = null!;

	// الموظف الذي سجّل الرصيد
	[Required]
	[MaxLength(450)]
	public string CreatedByUserId { get; set; } = string.Empty;

	public DateTime CreatedAtUtc { get; set; }
		= DateTime.UtcNow;
}
