using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Quotes;

namespace PrintingPlatform.Web.Controllers;

[Authorize]
public class QuotesController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public QuotesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Филтърът ограничава резултатите до записите на влезлия потребител.
        var items = await _dbContext.Quotes
            .AsNoTracking()
            .Where(item => item.PrintRequest.CustomerId == userId)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new QuoteListItemViewModel
            {
                Id = item.Id,
                TotalPrice = item.TotalPrice,
                Currency = item.Currency
            })
            .ToListAsync();

        return View(items);
    }
}
