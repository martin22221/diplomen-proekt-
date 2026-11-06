using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Requests;

public class PrintRequestListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public RequestStatus Status { get; set; }
}
