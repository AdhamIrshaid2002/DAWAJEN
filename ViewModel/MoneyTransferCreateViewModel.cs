
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class MoneyTransferCreateViewModel
	: IValidatableObject
{
	[Required(ErrorMessage = "التاريخ مطلوب")]
	[DataType(DataType.Date)]
	public DateOnly TransferDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الحساب المحوّل منه")]
	public int FromMoneyAccountId { get; set; }

	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الحساب المحوّل إليه")]
	public int ToMoneyAccountId { get; set; }

	[Range(typeof(decimal),
		"0.01",
		"9999999999999999.99",
		ErrorMessage = "أدخل مبلغاً أكبر من صفر")]
	public decimal Amount { get; set; }

	[Required(ErrorMessage = "البيان مطلوب")]
	[StringLength(500)]
	public string Description { get; set; }
		= string.Empty;

	[StringLength(100)]
	public string? ReferenceNumber { get; set; }

	public Guid IdempotencyKey { get; set; }
		= Guid.NewGuid();

	public List<SelectListItem> MoneyAccounts { get; set; }
		= new();

	public IEnumerable<ValidationResult> Validate(
		ValidationContext validationContext)
	{
		if (FromMoneyAccountId > 0 &&
			FromMoneyAccountId == ToMoneyAccountId)
		{
			yield return new ValidationResult(
				"لا يمكن التحويل من الحساب إلى نفسه",
				new[]
				{
					nameof(ToMoneyAccountId)
				});
		}

		if (Amount > 0 &&
			decimal.Round(Amount, 2) != Amount)
		{
			yield return new ValidationResult(
				"المبلغ لا يجوز أن يتجاوز منزلتين عشريتين",
				new[] { nameof(Amount) });
		}

		if (IdempotencyKey == Guid.Empty)
		{
			yield return new ValidationResult(
				"معرّف العملية غير صالح",
				new[] { nameof(IdempotencyKey) });
		}
	}
}
