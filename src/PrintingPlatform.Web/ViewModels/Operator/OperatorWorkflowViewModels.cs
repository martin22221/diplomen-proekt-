using System.ComponentModel.DataAnnotations;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Operator;

public sealed record WorkflowDashboardViewModel(
    BoardPage Board,
    IReadOnlyList<(int Id, string Name)> Materials,
    IReadOnlyList<(int Id, string Name)> Services,
    string? Search,
    int? Material,
    int? Service);

public sealed class OperatorRequestViewModel
{
    public PrintRequest Request { get; init; } = null!;
    public QuoteForm Offer { get; init; } = new();
    public bool CanQuote { get; init; }
    public bool CanStartReview { get; init; }
    public bool CanReject { get; init; }

    // Изпратената оферта, за да може операторът да види какво е предложил.
    public Quote? SentQuote { get; init; }
    public int? OrderId { get; init; }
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
