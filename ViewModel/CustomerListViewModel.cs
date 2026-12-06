
namespace Dawajen.ViewModels;

public class CustomerListViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int BarnId { get; set; }

    public string BarnName { get; set; } = string.Empty;

    public bool IsLocked { get; set; }
}
