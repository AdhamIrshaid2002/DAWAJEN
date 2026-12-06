
using System.ComponentModel.DataAnnotations;

namespace Dawajen.ViewModels;

public class CashVoucherReverseViewModel
{
	public int Id { get; set; }

	[Required(ErrorMessage = "اذكر سبب عكس السند")]
	[StringLength(500, MinimumLength = 5,
		ErrorMessage = "اكتب سبباً واضحاً من 5 أحرف على الأقل")]
	public string Reason { get; set; } = "";
}
