using System;
using System.Collections.Generic;

namespace Dawajen.ViewModels;

public sealed class PartyStatementViewModel
{
    public int PartyId { get; set; }
    public string PartyName { get; set; } = "";
    public string AccountType { get; set; } = "Customer";
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }

    // Normalized to what is owed: customer -> owed to barn, supplier -> owed by barn.
    // These values include posted invoices + party opening balances + linked AR/AP cash vouchers.
    public decimal OpeningMovement { get; set; }
    public decimal ClosingMovement { get; set; }
    public List<PartyStatementRowViewModel> Rows { get; set; } = new();
}

public sealed class PartyStatementRowViewModel
{
    public DateOnly Date { get; set; }
    public string SourceType { get; set; } = "Voucher"; // Voucher | PartyOpeningBalance | Invoice
    public int SourceId { get; set; }
    public int VoucherId { get; set; } // Backwards-compatible for voucher rows
    public string VoucherNumber { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsReversal { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }

    // Direction-adjusted owed amount: Customer = Debit - Credit; Supplier = Credit - Debit.
    public decimal RunningMovement { get; set; }
}
