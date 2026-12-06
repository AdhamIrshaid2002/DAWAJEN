using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class StockItemForm
{
    public int Id { get; set; }
    [Required,MaxLength(50)] public string Code { get; set; } = "";
    [Required,MaxLength(150)] public string Name { get; set; } = "";
    [Required,MaxLength(30)] public string Category { get; set; } = "Feed";
    [Required,MaxLength(25)] public string Unit { get; set; } = "كيس";
    [Range(typeof(decimal),"0","999999999")] public decimal MinimumQuantity { get; set; }
}
public class StockMovementForm
{
    [Range(1,int.MaxValue)] public int StockItemId { get; set; }
    [Required] public string Kind { get; set; } = "Receipt";
    public DateOnly MovementDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Range(typeof(decimal),"0.001","999999999")] public decimal Quantity { get; set; }
    [Range(typeof(decimal),"0","999999999")] public decimal UnitCost { get; set; }
    public int? ProductionCycleId { get; set; }
    public int? InvoiceLineId { get; set; }
    [Required,MaxLength(350)] public string Description { get; set; } = "";
}
public class GrowthForm
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int ProductionCycleId { get; set; }
    public DateOnly RecordDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Range(typeof(decimal),"0.001","999999")] public decimal AverageWeightKg { get; set; }
    [Range(typeof(decimal),"0","999999999")] public decimal FeedUsedKg { get; set; }
    [Range(1,1000000)] public int SampleSize { get; set; } = 10;
    [MaxLength(500)] public string? Notes { get; set; }
}
