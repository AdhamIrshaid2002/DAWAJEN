using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

public class FarmStockMovement
{
    public int Id { get; set; }
    public int BarnId { get; set; }
    public int FarmStockItemId { get; set; }
    public FarmStockItem FarmStockItem { get; set; } = null!;
    [Required, MaxLength(15)] public string Kind { get; set; } = "Receipt"; // Receipt / Issue
    public DateOnly MovementDate { get; set; }
    [Precision(18,3)] public decimal Quantity { get; set; }
    [Precision(18,4)] public decimal UnitCost { get; set; }
    public int? ProductionCycleId { get; set; }
    public int? InvoiceLineId { get; set; }
    public InvoiceLine? InvoiceLine { get; set; }
    [Required,MaxLength(350)] public string Description { get; set; } = "";
    [Required,MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
