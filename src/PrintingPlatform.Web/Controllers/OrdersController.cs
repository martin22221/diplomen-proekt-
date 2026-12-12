using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.ViewModels.Orders;

namespace PrintingPlatform.Web.Controllers;

[Authorize(Policy = AccessPolicies.Customer)]
public class OrdersController(PrintingRepository repository) : Controller
{
    private string CustomerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await repository.OrdersAsync(CustomerId);
        return View(orders.Select(item => new OrderListItemViewModel
        {
            Id = item.Id,
            Title = item.Quote.PrintRequest.Title,
            Status = item.Status
        }).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await repository.FindOrderAsync(id, CustomerId);
        return order is null ? NotFound() : View(new OrderDetailsViewModel(order, []));
    }
}
