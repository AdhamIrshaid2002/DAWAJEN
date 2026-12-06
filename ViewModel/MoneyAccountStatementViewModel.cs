
namespace Dawajen.ViewModels;

public class MoneyAccountStatementViewModel
{
	public int MoneyAccountId { get; set; }

	public string MoneyAccountName { get; set; }
		= string.Empty;

	public string MoneyAccountKind { get; set; }
		= string.Empty;

	public string AccountingCode { get; set; }
		= string.Empty;

	public string AccountingName { get; set; }
		= string.Empty;

	public DateOnly? FromDate { get; set; }

	public DateOnly? ToDate { get; set; }

	public decimal OpeningBalance { get; set; }

	public decimal TotalDebit { get; set; }

	public decimal TotalCredit { get; set; }

	public decimal ClosingBalance { get; set; }

	public List<MoneyAccountStatementRowViewModel> Rows
	{ get; set; } = new();
}

public class MoneyAccountStatementRowViewModel
{
	public int JournalEntryId { get; set; }

	public int JournalEntryLineId { get; set; }

	public DateOnly EntryDate { get; set; }

	public string Description { get; set; }
		= string.Empty;

	public string? ReferenceNumber { get; set; }

	public decimal Debit { get; set; }

	public decimal Credit { get; set; }

	public decimal RunningBalance { get; set; }
}
