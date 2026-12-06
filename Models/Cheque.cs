
using System;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class Cheque
{
	public int Id { get; set; }

	// عزل بيانات كل بركس
	public int BarnId { get; set; }
	public Barn Barn { get; set; } = null!;

	// Received = وارد | Issued = صادر
	[Required, MaxLength(10)]
	public string Direction { get; set; } = "Received";

	[Required, MaxLength(50)]
	public string ChequeNumber { get; set; } = string.Empty;

	[Required, MaxLength(120)]
	public string BankName { get; set; } = string.Empty;

	public DateOnly IssueDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	public DateOnly DueDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[Range(typeof(decimal), "0.01", "9999999999999999.99")]
	public decimal Amount { get; set; }

	[Required, MaxLength(3)]
	public string Currency { get; set; } = "ILS";

	// العميل أو المورد
	public int? PartyId { get; set; }
	public Party? Party { get; set; }

	// Pending, Deposited, Cleared, Returned, Cancelled
	[Required, MaxLength(15)]
	public string Status { get; set; } = "Pending";

	// الحساب البنكي الذي سيتم التحصيل أو الصرف من خلاله
	public int? MoneyAccountId { get; set; }
	public MoneyAccount? MoneyAccount { get; set; }

	// تاريخ إيداع الشيك الوارد
	public DateTime? DepositedAtUtc { get; set; }

	// رقم قيد الاعتراف المحاسبي بالشيك
	public int? RecognitionJournalEntryId { get; set; }

	// رقم قيد التحصيل أو الصرف البنكي
	public int? SettlementJournalEntryId { get; set; }

	// رقم قيد معالجة الإرجاع إن حدث
	public int? ReturnJournalEntryId { get; set; }

	// تاريخ التسوية النهائية
	public DateTime? SettledAtUtc { get; set; }

	[MaxLength(500)]
	public string? Notes { get; set; }

	[Required, MaxLength(450)]
	public string CreatedByUserId { get; set; }
		= string.Empty;

	// سند القبض المرتبط بالشيك
	public int? LinkedCashVoucherId { get; set; }

	// سند الصرف المرتبط بالشيك الصادر
	public int? LinkedPaymentVoucherId { get; set; }

	public CashVoucher? LinkedPaymentVoucher { get; set; }


	[MaxLength(400)]
	public string? ReturnReason { get; set; }

	public DateTime? ReturnedAtUtc { get; set; }


	public CashVoucher? LinkedCashVoucher { get; set; }

	// الحذف المنطقي
	public bool IsDeleted { get; set; } = false;

	public DateTime? DeletedAtUtc { get; set; }

	[MaxLength(450)]
	public string? DeletedByUserId { get; set; }


	public DateTime CreatedAtUtc { get; set; }
		= DateTime.UtcNow;
}
