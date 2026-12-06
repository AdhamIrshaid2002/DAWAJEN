using System;
using System.Collections.Generic;
using Dawajen.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public sealed class CycleInsightsViewModel
{
    public int? CycleId { get; set; }
    public string? CycleName { get; set; }
    public string? CycleStatus { get; set; }
    public int InitialChicks { get; set; }
    public int TotalMortality { get; set; }
    public int SoldBirds { get; set; }
    public int RemainingBirds => Math.Max(0, InitialChicks - TotalMortality - SoldBirds);
    public int BirdsAfterMortality => Math.Max(0, InitialChicks - TotalMortality);
    public decimal SalesTotal { get; set; }
    public decimal PurchasesTotal { get; set; }
    public decimal StockReceiptValue { get; set; }
    public decimal StockIssueCost { get; set; }
    // Operational breakdown; never add these amounts to stock issue costs as expenses.
    public decimal InventoryPurchaseLines { get; set; }
    public decimal NonInventoryPurchaseLines { get; set; }
    public decimal CategorizedPurchases { get; set; }
    public List<CycleExpenseCategoryRow> ExpenseCategories { get; set; } = new();
    public int SaleInvoices { get; set; }
    public int PurchaseInvoices { get; set; }
    public List<SelectListItem> Cycles { get; set; } = new();
    public List<CycleInvoiceRow> Invoices { get; set; } = new();
    public List<CycleItemRow> SaleItems { get; set; } = new();
    public List<CycleStockRow> StockMoves { get; set; } = new();
    public List<CycleGrowthRow> Growth { get; set; } = new();
    public List<CycleMortalityRow> Mortality { get; set; } = new();
}

public sealed class CycleInvoiceRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Type { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Party { get; set; } = "";
    public decimal Total { get; set; }
}
public sealed class CycleItemRow
{
    public string Description { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Value { get; set; }
}
public sealed class CycleStockRow
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Kind { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Value { get; set; }
    public int? InvoiceLineId { get; set; }
}
public sealed class CycleGrowthRow
{
    public DateOnly Date { get; set; }
    public decimal AverageWeightKg { get; set; }
    public decimal FeedUsedKg { get; set; }
    public int SampleSize { get; set; }
}
public sealed class CycleMortalityRow
{
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}

public sealed class CycleExpenseCategoryRow
{
    public string Category { get; set; } = "";
    public int Count { get; set; }
    public decimal Amount { get; set; }
}
