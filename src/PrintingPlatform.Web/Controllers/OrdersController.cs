using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Orders;

namespace PrintingPlatform.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public OrdersController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Филтърът ограничава резултатите до записите на влезлия потребител.
        var items = await _dbContext.Orders
            .AsNoTracking()
            .Where(item => item.Quote.PrintRequest.CustomerId == userId)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new OrderListItemViewModel
            {
                Id = item.Id,
                Status = item.Status
            })
            .ToListAsync();

        return View(items);
    }
}
