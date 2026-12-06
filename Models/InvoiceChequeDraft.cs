using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

// تفاصيل شيك مخطط ضمن مسودة الفاتورة؛ ليس شيكاً مُسجلاً في صندوق الشيكات بعد.
public class InvoiceChequeDraft
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    // Links the draft cheque to the single live cheque created on invoice posting.
    public int? PostedChequeId { get; set; }
    public Cheque? PostedCheque { get; set; }

    [Required, MaxLength(50)]
    public string ChequeNumber { get; set; } = string.Empty;
    [Required, MaxLength(120)]
    public string BankName { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    [Precision(18, 2)]
    public decimal Amount { get; set; }
}
