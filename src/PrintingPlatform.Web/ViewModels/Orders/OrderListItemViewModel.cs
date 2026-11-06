using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Orders;

public class OrderListItemViewModel
{
    public int Id { get; set; }

    public OrderStatus Status { get; set; }
}
