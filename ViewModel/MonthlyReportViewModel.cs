
namespace Dawajen.ViewModels;

public class MonthlyReportViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }

    public string BarnName { get; set; } = string.Empty;

    public int StartedCycles { get; set; }
    public int InitialChicks { get; set; }
    public int CompletedCycles { get; set; }
    public int TotalDead { get; set; }

    public List<MonthlyMortalityRow> Records { get; set; }
        = new();
}

public class MonthlyMortalityRow
{
    public DateOnly Date { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public int DeadCount { get; set; }
}
