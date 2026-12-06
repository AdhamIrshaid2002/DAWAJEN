
namespace Dawajen.Models;

public class BarnAssignment
{
    public int Id { get; set; }

    public int BarnId { get; set; }
    public Barn Barn { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
}
