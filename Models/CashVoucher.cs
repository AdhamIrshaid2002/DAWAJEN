
using System;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class CashVoucher
{
	public int Id { get; set; }

	public int BarnId { get; set; }
	public Barn Barn { get; set; } = null!;

	[Required, MaxLength(80)]
	public string VoucherNumber { get; set; } = "";

	// Receipt = قبض
	// Payment = صرف
	[Required, MaxLength(10)]
	public string Type { get; set; } = "Receipt";

	public DateOnly VoucherDate { get; set; }

	public int MoneyAccountId { get; set; }
	public MoneyAccount MoneyAccount { get; set; } = null!;

	public int CounterAccountingAccountId { get; set; }
	public AccountingAccount CounterAccountingAccount { get; set; } = null!;

	public int? PartyId { get; set; }
	public Party? Party { get; set; }

	public decimal Amount { get; set; }

	[Required, MaxLength(500)]
	public string Description { get; set; } = "";

	[MaxLength(100)]
	public string? ExternalReference { get; set; }

	// Posted / Reversed
	[Required, MaxLength(10)]
	public string Status { get; set; } = "Posted";

	public int JournalEntryId { get; set; }
	public JournalEntry JournalEntry { get; set; } = null!;

	public int? ReversalJournalEntryId { get; set; }
	public JournalEntry? ReversalJournalEntry { get; set; }

	public Guid IdempotencyKey { get; set; }

	[Required, MaxLength(450)]
	public string CreatedByUserId { get; set; } = "";

	public DateTime CreatedAtUtc { get; set; }
		= DateTime.UtcNow;

	public DateTime? ReversedAtUtc { get; set; }

	[MaxLength(500)]
	public string? ReversalReason { get; set; }
}
