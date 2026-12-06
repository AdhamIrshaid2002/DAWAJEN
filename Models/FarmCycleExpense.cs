using System.ComponentModel.DataAnnotations;
namespace Dawajen.Models;
// Operational categorization of an already posted purchase-invoice line.
// Does NOT create an additional accounting expense.
public class FarmCycleExpense
{
    public int Id { get; set; }
    public int BarnId { get; set; }
    public int ProductionCycleId { get; set; }
    public ProductionCycle ProductionCycle { get; set; } = null!;
    public int InvoiceLineId { get; set; }
    public InvoiceLine InvoiceLine { get; set; } = null!;
    [Required,MaxLength(30)] public string Category { get; set; } = "Feed";
    [MaxLength(350)] public string? Notes { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
