namespace PrintingPlatform.Web.ViewModels.Quotes;

public class QuoteListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public QuoteState State { get; set; }

    public decimal TotalPrice { get; set; }

    public string Currency { get; set; } = string.Empty;
}
