
namespace Dawajen.Models;

public class FarmMember
{
    public int FarmId { get; set; }

    public Farm Farm { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public string Role { get; set; } = "Worker";

    public bool IsActive { get; set; } = true;
}
