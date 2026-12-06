
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class Party
{
    public int Id { get; set; }

    // كل طرف مرتبط ببركس محدد
    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

	public bool IsDeleted { get; set; } = false;

	public DateTime? DeletedAtUtc { get; set; }

	[System.ComponentModel.DataAnnotations.MaxLength(450)]
	public string? DeletedByUserId { get; set; }


	[Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? CompanyName { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(30)]
    public string? AlternativePhone { get; set; }

    [EmailAddress]
    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(50)]
    public string? TaxNumber { get; set; }

    public bool IsSupplier { get; set; }

    public bool IsCustomer { get; set; }

    [Range(0, 999999999)]
    public decimal CreditLimit { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
