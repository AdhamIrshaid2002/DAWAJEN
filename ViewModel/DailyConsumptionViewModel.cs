using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class DailyConsumptionLineInput
{
    [Range(1, int.MaxValue, ErrorMessage = "اختر الصنف.")]
    public int StockItemId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999", ErrorMessage = "أدخل كمية أكبر من الصفر.")]
    public decimal Quantity { get; set; }
}

public class DailyConsumptionViewModel
{
    [Range(1, int.MaxValue)] public int CycleId { get; set; }
    public string CycleName { get; set; } = "";
    public DateOnly CycleStartDate { get; set; }
    public int Year { get; set; } = DateTime.Today.Year;
    [Range(1, 12)] public int Month { get; set; } = DateTime.Today.Month;
    [Range(1, 31)] public int Day { get; set; } = DateTime.Today.Day;
    [MaxLength(300)] public string? Notes { get; set; }
    public List<DailyConsumptionLineInput> Lines { get; set; } = new() { new() };
    public List<SelectListItem> StockItems { get; set; } = new();
}
