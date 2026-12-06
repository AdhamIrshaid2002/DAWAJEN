
using System.ComponentModel.DataAnnotations;

namespace Dawajen.Models;

public class JournalEntry
{
    public int Id { get; set; }

    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

	public bool IsDeleted { get; set; } = false;

	public DateTime? DeletedAtUtc { get; set; }

	[System.ComponentModel.DataAnnotations.MaxLength(450)]
	public string? DeletedByUserId { get; set; }

	public int? ReversalJournalEntryId { get; set; }


	public DateOnly EntryDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    // Draft / Posted
    public string Status { get; set; } = "Draft";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PostedAt { get; set; }

    public ICollection<JournalEntryLine> Lines { get; set; }
        = new List<JournalEntryLine>();

    // حماية من اعتماد نفس القيد بالتزامن
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
