using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dawajen.ViewModels;

public class InvoiceLineInputViewModel
{
    public int? FarmStockItemId { get; set; }
    public bool IsLiveBirdSale { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = "وحدة";
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
}

public class InvoiceChequeInputViewModel
{
    public string ChequeNumber { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly DueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public decimal Amount { get; set; }
}

public class InvoiceFormViewModel
{
    public int? Id { get; set; }
    [Required] public string Type { get; set; } = "Sale";
    public DateOnly InvoiceDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Range(1, int.MaxValue, ErrorMessage = "اختر العميل أو المورد")]
    public int PartyId { get; set; }
    public int? ProductionCycleId { get; set; }
    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal CashPlanned { get; set; }
    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal BankPlanned { get; set; }
    public int? CashMoneyAccountId { get; set; }
    public int? BankMoneyAccountId { get; set; }
    public List<SelectListItem> CashAccounts { get; set; } = new();
    public List<SelectListItem> BankAccounts { get; set; } = new();
    [MaxLength(500)] public string? Notes { get; set; }
    public List<InvoiceLineInputViewModel> Lines { get; set; } = new();
    public List<InvoiceChequeInputViewModel> Cheques { get; set; } = new();
    public List<SelectListItem> StockItems { get; set; } = new();
    public List<SelectListItem> Parties { get; set; } = new();
    public List<SelectListItem> Cycles { get; set; } = new();
}
