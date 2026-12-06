using System.ComponentModel.DataAnnotations;
namespace Dawajen.ViewModels;
public class FarmExpenseForm
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int ProductionCycleId { get; set; }
    [Range(1,int.MaxValue)] public int InvoiceLineId { get; set; }
    [Required,MaxLength(30)] public string Category { get; set; } = "Feed";
    [MaxLength(350)] public string? Notes { get; set; }
}
