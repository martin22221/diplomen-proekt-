using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Services;

namespace PrintingPlatform.Web.Controllers;

public class ServicesController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public ServicesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _dbContext.PrintServices
            .AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new ServiceListItemViewModel
            {
                Name = item.Name,
                Description = item.Description
            })
            .ToListAsync();

        return View(items);
    }
}
