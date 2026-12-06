
namespace Dawajen.Models;

public class Farm
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Location { get; set; }

    public string? PhoneNumber { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public ICollection<Barn> Barns { get; set; }
        = new List<Barn>();

    public ICollection<FarmMember> Members { get; set; }
        = new List<FarmMember>();
}
