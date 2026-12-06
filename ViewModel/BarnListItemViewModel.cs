
namespace Dawajen.ViewModels;

public class BarnListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

	public int? Capacity { get; set; }

	public bool IsActive { get; set; }

    public bool IsAssigned { get; set; }

    public string? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerEmail { get; set; }

    public bool CustomerIsLocked { get; set; }
}
