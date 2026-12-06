
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class CreateCustomerViewModel
{
    [Required(ErrorMessage = "اسم الزبون مطلوب")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Range(1, int.MaxValue,
        ErrorMessage = "اختر البركس")]
    public int BarnId { get; set; }

    public List<SelectListItem> AvailableBarns { get; set; }
        = new();
}
