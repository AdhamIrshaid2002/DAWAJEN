using System;
using System.Collections.Generic;

namespace Dawajen.ViewModels;

public sealed class OperationsNotice
{
    public string Category { get; set; } = "";
    public string Severity { get; set; } = "info";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Controller { get; set; } = "";
    public string Action { get; set; } = "Index";
    public int? RouteId { get; set; }
}

public sealed class OperationsCenterViewModel
{
    public string BarnName { get; set; } = "";
    public DateOnly Today { get; set; }
    public int DraftInvoices { get; set; }
    public int PostedInvoices { get; set; }
    public int PendingCheques { get; set; }
    public int OverdueCheques { get; set; }
    public int DueSoonCheques { get; set; }
    public int LowStockItems { get; set; }
    public int ActiveCycles { get; set; }
    public int Parties { get; set; }
    public int PostedJournalEntries { get; set; }
    public int UnbalancedJournalEntries { get; set; }
    public decimal PostedDebits { get; set; }
    public decimal PostedCredits { get; set; }
    public List<OperationsNotice> Notices { get; set; } = new();
}

public sealed class AdminOperationsViewModel
{
    public int Barns { get; set; }
    public int ActiveBarns { get; set; }
    public int AssignedEmployees { get; set; }
    public int UnassignedBarns { get; set; }
}
