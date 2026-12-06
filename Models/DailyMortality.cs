
namespace Dawajen.Models;

public class DailyMortality
{
    public int Id { get; set; }

    public int ProductionCycleId { get; set; }

    public ProductionCycle ProductionCycle
    { get; set; } = null!;

    public DateOnly RecordDate { get; set; }

    public int DeadCount { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
