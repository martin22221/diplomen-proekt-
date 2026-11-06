using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Materials;

namespace PrintingPlatform.Web.Controllers;

public class MaterialsController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public MaterialsController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _dbContext.Materials
            .AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new MaterialListItemViewModel
            {
                Name = item.Name,
                Description = item.Description
            })
            .ToListAsync();

        return View(items);
    }
}
