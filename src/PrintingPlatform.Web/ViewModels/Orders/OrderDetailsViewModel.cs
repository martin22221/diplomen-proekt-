using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Orders;

public sealed record OrderDetailsViewModel(Order Order, IReadOnlyList<OrderStatus> NextStatuses);
