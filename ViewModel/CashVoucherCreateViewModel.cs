
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class CashVoucherCreateViewModel : IValidatableObject
{
	[Required]
	[RegularExpression("^(Receipt|Payment)$",
		ErrorMessage = "نوع السند غير صحيح")]
	public string Type { get; set; } = "Receipt";

	[Required(ErrorMessage = "التاريخ مطلوب")]
	[DataType(DataType.Date)]
	public DateOnly VoucherDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الصندوق أو البنك")]
	public int MoneyAccountId { get; set; }

	[Range(1, int.MaxValue,
		ErrorMessage = "اختر الحساب المقابل")]
	public int CounterAccountingAccountId { get; set; }

	public int? PartyId { get; set; }

	[Range(typeof(decimal),
		"0.01",
		"9999999999999999.99",
		ErrorMessage = "أدخل مبلغاً موجباً")]
	public decimal Amount { get; set; }

	[Required(ErrorMessage = "البيان مطلوب")]
	[StringLength(500)]
	public string Description { get; set; } = "";

	[StringLength(100)]
	public string? ExternalReference { get; set; }

	public Guid IdempotencyKey { get; set; }
		= Guid.NewGuid();

	public List<SelectListItem> MoneyAccounts { get; set; }
		= new();

	public List<SelectListItem> CounterAccounts { get; set; }
		= new();

	public List<SelectListItem> Parties { get; set; }
		= new();

	public IEnumerable<ValidationResult> Validate(
		ValidationContext context)
	{
		if (Amount > 0 &&
			decimal.Round(Amount, 2) != Amount)
		{
			yield return new ValidationResult(
				"المبلغ يجب ألا يتجاوز منزلتين عشريتين",
				new[] { nameof(Amount) });
		}

		if (IdempotencyKey == Guid.Empty)
		{
			yield return new ValidationResult(
				"أعد فتح النموذج لإنشاء السند",
				new[] { nameof(IdempotencyKey) });
		}
	}
}
