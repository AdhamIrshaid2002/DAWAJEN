using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public sealed class CycleCostViewModel
{
    public int? CycleId { get; set; }
    public string CycleName { get; set; } = "";
    public string CycleStatus { get; set; } = "";
    public List<SelectListItem> Cycles { get; set; } = new();
    public int InitialChicks { get; set; }
    public int Mortality { get; set; }
    public decimal SoldBirds { get; set; }
    public decimal BirdsAvailable => InitialChicks - Mortality - SoldBirds;
    public decimal LiveBirdSalesRevenue { get; set; }
    public decimal OtherSalesRevenue { get; set; }
    public decimal TotalRevenue => LiveBirdSalesRevenue + OtherSalesRevenue;
    public decimal StockConsumptionCost { get; set; }
    public decimal DirectNonStockCost { get; set; }
    public decimal RecordedOperatingCost => StockConsumptionCost + DirectNonStockCost;
    public decimal IndicativeMargin => TotalRevenue - RecordedOperatingCost;
    public decimal? CostPerBirdSold => SoldBirds > 0 ? RecordedOperatingCost / SoldBirds : null;
    public decimal? AvgWeightKg { get; set; }
    public decimal? EstimatedSoldKg => AvgWeightKg > 0 && SoldBirds > 0 ? AvgWeightKg * SoldBirds : null;
    public decimal? EstimatedCostPerKg => EstimatedSoldKg > 0 ? RecordedOperatingCost / EstimatedSoldKg : null;
    public int NonStockLineCount { get; set; }
    public int StockIssueCount { get; set; }
    public int MissingAllocationCount { get; set; }
    public int ExcludedSaleStockIssues { get; set; }
    public List<CycleCostRow> CostRows { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}
public sealed class CycleCostRow
{
    public string Name { get; set; } = "";
    public string Source { get; set; } = "";
    public decimal Amount { get; set; }
}
