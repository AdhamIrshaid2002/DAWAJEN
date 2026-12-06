using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

public class FarmGrowthRecord
{
    public int Id { get; set; }
    public int BarnId { get; set; }
    public int ProductionCycleId { get; set; }
    public ProductionCycle ProductionCycle { get; set; } = null!;
    public DateOnly RecordDate { get; set; }
    [Precision(18,3)] public decimal AverageWeightKg { get; set; }
    [Precision(18,3)] public decimal FeedUsedKg { get; set; }
    public int SampleSize { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
