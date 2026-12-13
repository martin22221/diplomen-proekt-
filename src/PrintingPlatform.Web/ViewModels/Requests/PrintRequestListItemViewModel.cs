using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Requests;

public class PrintRequestListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string MaterialName { get; set; } = string.Empty;

    public string ServiceName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int? FileId { get; set; }

    public string Color { get; set; } = string.Empty;

    public RequestStatus Status { get; set; }
}
