using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

// هذه المرحلة مسودات فقط. لا تُنشئ قيوداً مالية أو شيكات فعلية.
public class Invoice
{
    public int Id { get; set; }
    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

    [Required, MaxLength(10)]
    public string Type { get; set; } = "Sale"; // Sale / Purchase

    [Required, MaxLength(80)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateOnly InvoiceDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int PartyId { get; set; }
    public Party Party { get; set; } = null!;
    public int? ProductionCycleId { get; set; }

    // Set only after the accounting journal has been posted successfully.
    public int? JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public DateTime? PostedAtUtc { get; set; }

    [Required, MaxLength(15)]
    public string Status { get; set; } = "Draft";

    // Selected financial accounts are stored on the draft so posting is deterministic.
    public int? CashMoneyAccountId { get; set; }
    public int? BankMoneyAccountId { get; set; }
    public int? CashVoucherId { get; set; }
    public int? BankVoucherId { get; set; }
    public int? ReversalJournalEntryId { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    [MaxLength(450)] public string? CancelledByUserId { get; set; }

    [Precision(18, 2)]
    public decimal CashPlanned { get; set; }
    [Precision(18, 2)]
    public decimal BankPlanned { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    [MaxLength(450)]
    public string? DeletedByUserId { get; set; }
    [Required, MaxLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<InvoiceLine> Lines { get; set; } = new();
    public List<InvoiceChequeDraft> ChequeDrafts { get; set; } = new();

    [NotMapped]
    public decimal Total => Lines.Sum(x => x.Quantity * x.UnitPrice);
    [NotMapped]
    public decimal ChequesTotal => ChequeDrafts.Sum(x => x.Amount);
    [NotMapped]
    public decimal CreditPlanned => Total - CashPlanned - BankPlanned - ChequesTotal;
}
