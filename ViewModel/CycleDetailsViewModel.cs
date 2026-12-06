
using Dawajen.Models;

namespace Dawajen.ViewModels;

public class CycleDetailsViewModel
{
    public ProductionCycle Cycle { get; set; } = null!;

    public List<DailyMortality> Records { get; set; }
        = new();

    public int TotalDead { get; set; }

    public int Remaining { get; set; }

    public decimal MortalityPercentage { get; set; }
}
