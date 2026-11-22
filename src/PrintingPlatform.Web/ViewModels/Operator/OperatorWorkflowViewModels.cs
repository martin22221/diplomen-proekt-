using System.ComponentModel.DataAnnotations;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Operator;

public sealed record WorkflowDashboardViewModel(IReadOnlyList<PrintRequest> Requests, IReadOnlyList<Order> Orders);

public sealed class OperatorRequestViewModel
{
    public PrintRequest Request { get; init; } = null!;
    public QuoteForm Offer { get; init; } = new();
    public bool CanQuote { get; init; }
}

public sealed class QuoteForm
{
    [Required, StringLength(16)]
    [Display(Name = "Цена в EUR")]
    public string TotalPrice { get; set; } = string.Empty;

    [Range(1, 365)]
    [Display(Name = "Срок за изработка (дни)")]
    public int ProductionDays { get; set; } = 3;

    [Range(1, 365)]
    [Display(Name = "Валидност на офертата (дни)")]
    public int ValidForDays { get; set; } = 7;

    [StringLength(2000)]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }
}
