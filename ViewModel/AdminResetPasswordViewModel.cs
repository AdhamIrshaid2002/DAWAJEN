
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class AdminResetPasswordViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword),
        ErrorMessage = "كلمتا المرور غير متطابقتين")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
