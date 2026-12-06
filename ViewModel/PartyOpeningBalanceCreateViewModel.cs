using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class PartyOpeningBalanceCreateViewModel
{
	[Range(1, int.MaxValue, ErrorMessage = "اختر عميلاً أو مورداً")]
	public int PartyId { get; set; }

	[Required]
	public string Direction { get; set; } = "Customer";

	public DateOnly OpeningDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

	[Range(typeof(decimal), "0.01", "999999999.99", ErrorMessage = "أدخل مبلغاً موجباً")]
	public decimal Amount { get; set; }

	[Range(1, int.MaxValue, ErrorMessage = "اختر الحساب المقابل")]
	public int CounterAccountingAccountId { get; set; }

	[Required, MaxLength(500)]
	public string Description { get; set; } = "رصيد افتتاحي للذمم";

	public List<SelectListItem> Parties { get; set; } = new();
	public List<SelectListItem> CounterAccounts { get; set; } = new();
}
