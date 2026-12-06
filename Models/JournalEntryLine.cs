
namespace Dawajen.Models;

public class JournalEntryLine
{
    public int Id { get; set; }

    public int JournalEntryId { get; set; }

    public JournalEntry JournalEntry { get; set; } = null!;

    public int AccountingAccountId { get; set; }

    public AccountingAccount AccountingAccount { get; set; }
        = null!;

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }
}
