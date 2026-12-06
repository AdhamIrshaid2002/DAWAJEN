
namespace Dawajen.Models;

public class ProductionCycle
{
    public int Id { get; set; }

    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

    public string CycleName { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public int InitialChickCount { get; set; }

    public decimal ChickPurchasePrice { get; set; }

    public string? Breed { get; set; }

    public string Status { get; set; } = "Active";
}
