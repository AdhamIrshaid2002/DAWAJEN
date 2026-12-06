
using Microsoft.AspNetCore.Identity;

namespace Dawajen.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public ICollection<BarnAssignment> BarnAssignments
    { get; set; } = new List<BarnAssignment>();
}
