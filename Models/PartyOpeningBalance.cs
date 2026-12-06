using System;
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class PartyOpeningBalance
{
	public int Id { get; set; }
	public int BarnId { get; set; }
	public Barn Barn { get; set; } = null!;
	public int PartyId { get; set; }
	public Party Party { get; set; } = null!;

	// Customer: customer owes the barn; Supplier: barn owes supplier.
	[Required, MaxLength(10)]
	public string Direction { get; set; } = "Customer";
	public DateOnly OpeningDate { get; set; }

	[Range(typeof(decimal), "0.01", "999999999.99")]
	public decimal Amount { get; set; }

	public int CounterAccountingAccountId { get; set; }
	public AccountingAccount CounterAccountingAccount { get; set; } = null!;

	[Required, MaxLength(500)]
	public string Description { get; set; } = string.Empty;
	public int JournalEntryId { get; set; }
	public JournalEntry JournalEntry { get; set; } = null!;

	public bool IsReversed { get; set; }
	public int? ReversalJournalEntryId { get; set; }
	public JournalEntry? ReversalJournalEntry { get; set; }
	public DateTime? ReversedAtUtc { get; set; }
	[MaxLength(450)]
	public string? ReversedByUserId { get; set; }

	[Required, MaxLength(450)]
	public string CreatedByUserId { get; set; } = string.Empty;
	public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
