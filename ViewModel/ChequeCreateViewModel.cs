
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class ChequeCreateViewModel : IValidatableObject
{
	[Required(ErrorMessage = "نوع الشيك مطلوب")]
	[RegularExpression("^(Received|Issued)$",
		ErrorMessage = "نوع الشيك غير صحيح")]
	public string Direction { get; set; } = "Received";

	[Required(ErrorMessage = "رقم الشيك مطلوب")]
	[StringLength(50)]
	public string ChequeNumber { get; set; } = string.Empty;

	[Required(ErrorMessage = "اسم البنك مطلوب")]
	[StringLength(120)]
	public string BankName { get; set; } = string.Empty;

	[DataType(DataType.Date)]
	public DateOnly IssueDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[DataType(DataType.Date)]
	public DateOnly DueDate { get; set; }
		= DateOnly.FromDateTime(DateTime.Today);

	[Range(typeof(decimal), "0.01",
		"9999999999999999.99",
		ErrorMessage = "أدخل مبلغاً أكبر من صفر")]
	public decimal Amount { get; set; }

	public int? PartyId { get; set; }

	[StringLength(500)]
	public string? Notes { get; set; }

	public List<SelectListItem> Parties { get; set; }
		= new();

	public IEnumerable<ValidationResult> Validate(
		ValidationContext context)
	{
		if (IssueDate == default || DueDate == default)
		{
			yield return new ValidationResult(
				"تاريخ الإصدار والاستحقاق مطلوبان",
				new[] { nameof(IssueDate), nameof(DueDate) });
		}
		else if (DueDate < IssueDate)
		{
			yield return new ValidationResult(
				"تاريخ الاستحقاق لا يجوز أن يسبق تاريخ الإصدار",
				new[] { nameof(DueDate) });
		}

		if (Amount > 0 &&
			decimal.Round(Amount, 2) != Amount)
		{
			yield return new ValidationResult(
				"المبلغ يجب ألا يتجاوز منزلتين عشريتين",
				new[] { nameof(Amount) });
		}
	}
}
