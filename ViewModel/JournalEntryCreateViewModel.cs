
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class JournalEntryCreateViewModel
{
    [Required]
    [DataType(DataType.Date)]
    public DateOnly EntryDate { get; set; }
        = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "بيان القيد مطلوب")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    public List<JournalLineInputViewModel> Lines { get; set; }
        = new();
}

public class JournalLineInputViewModel
{
    public int AccountingAccountId { get; set; }

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }
}
