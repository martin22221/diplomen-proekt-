using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Orders;

public class OrderListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }
}
