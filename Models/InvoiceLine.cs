using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Dawajen.Models;

public class InvoiceLine
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    // Optional stock item. Null means a non-stock invoice line.
    public int? FarmStockItemId { get; set; }
    // An explicit live-bird sale from a production cycle, NOT a stock movement.
    public bool IsLiveBirdSale { get; set; }
    public FarmStockItem? FarmStockItem { get; set; }
    public Invoice Invoice { get; set; } = null!;
    [Required, MaxLength(200)]
    public string Description { get; set; } = string.Empty;
    [Required, MaxLength(25)]
    public string Unit { get; set; } = "وحدة";
    [Precision(18, 3)]
    public decimal Quantity { get; set; }
    [Precision(18, 2)]
    public decimal UnitPrice { get; set; }
}
