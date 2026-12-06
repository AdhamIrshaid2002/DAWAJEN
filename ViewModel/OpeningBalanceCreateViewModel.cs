
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class OpeningBalanceCreateViewModel
	: IValidatableObject
{
	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الصندوق أو الحساب البنكي")]
	public int MoneyAccountId { get; set; }

	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الحساب المقابل")]
	public int CounterAccountingAccountId { get; set; }

	[Required(ErrorMessage = "التاريخ مطلوب")]
	[DataType(DataType.Date)]
	public DateOnly OpeningDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[Range(typeof(decimal),
		"0.01",
		"9999999999999999.99",
		ErrorMessage = "أدخل مبلغاً موجباً")]
	public decimal Amount { get; set; }

	[Required(ErrorMessage = "البيان مطلوب")]
	[StringLength(500)]
	public string Description { get; set; }
		= "تسجيل الرصيد الافتتاحي";

	public List<SelectListItem> MoneyAccounts
	{ get; set; } = new();

	public List<SelectListItem> CounterAccounts
	{ get; set; } = new();

	public IEnumerable<ValidationResult> Validate(
		ValidationContext context)
	{
		if (Amount > 0 && decimal.Round(Amount, 2) != Amount)
		{
			yield return new ValidationResult(
				"المبلغ يجب ألا يتجاوز منزلتين عشريتين",
				new[] { nameof(Amount) });
		}
	}
}
