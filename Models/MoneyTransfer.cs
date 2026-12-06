
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class MoneyTransfer
{
	public int Id { get; set; }

	// البركس صاحب التحويل
	public int BarnId { get; set; }
	public Barn Barn { get; set; } = null!;

	// تاريخ التحويل
	public DateOnly TransferDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	// الحساب الذي خرجت منه الأموال
	public int FromMoneyAccountId { get; set; }
	public MoneyAccount FromMoneyAccount { get; set; }
		= null!;

	public bool IsDeleted { get; set; } = false;

	public DateTime? DeletedAtUtc { get; set; }

	[System.ComponentModel.DataAnnotations.MaxLength(450)]
	public string? DeletedByUserId { get; set; }

	public int? ReversalJournalEntryId { get; set; }


	// الحساب الذي دخلت إليه الأموال
	public int ToMoneyAccountId { get; set; }
	public MoneyAccount ToMoneyAccount { get; set; }
		= null!;

	// المبلغ
	[Range(typeof(decimal), "0.01", "9999999999999999.99")]
	public decimal Amount { get; set; }

	// بيان التحويل
	[Required]
	[MaxLength(500)]
	public string Description { get; set; }
		= string.Empty;

	// الرقم المرجعي
	[MaxLength(100)]
	public string? ReferenceNumber { get; set; }

	// القيد المحاسبي الناتج عن التحويل
	public int JournalEntryId { get; set; }
	public JournalEntry JournalEntry { get; set; }
		= null!;

	// لمنع تكرار العملية عند إعادة الإرسال
	public Guid IdempotencyKey { get; set; }
		= Guid.NewGuid();

	// الموظف الذي أنشأ التحويل
	[Required]
	[MaxLength(450)]
	public string CreatedByUserId { get; set; }
		= string.Empty;

	public DateTime CreatedAtUtc { get; set; }
		= DateTime.UtcNow;
}
