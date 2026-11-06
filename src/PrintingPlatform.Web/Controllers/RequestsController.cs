using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Requests;

namespace PrintingPlatform.Web.Controllers;

[Authorize]
public class RequestsController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public RequestsController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Филтърът ограничава резултатите до записите на влезлия потребител.
        var items = await _dbContext.PrintRequests
            .AsNoTracking()
            .Where(item => item.CustomerId == userId)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new PrintRequestListItemViewModel
            {
                Id = item.Id,
                Title = item.Title,
                Status = item.Status
            })
            .ToListAsync();

        return View(items);
    }
}
