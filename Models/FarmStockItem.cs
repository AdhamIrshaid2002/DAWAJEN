using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

public class FarmStockItem
{
    public int Id { get; set; }
    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;
    [Required, MaxLength(50)] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    [Required, MaxLength(30)] public string Category { get; set; } = "Feed";
    [Required, MaxLength(25)] public string Unit { get; set; } = "كيس";
    [Precision(18,3)] public decimal QuantityOnHand { get; set; }
    [Precision(18,3)] public decimal MinimumQuantity { get; set; }
    [Precision(18,4)] public decimal AverageUnitCost { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
