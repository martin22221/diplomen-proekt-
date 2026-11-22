using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Services;

namespace PrintingPlatform.Web.Controllers;

public class ServicesController(PrintingRepository repository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await repository.ServicesAsync(activeOnly: true);
        return View(items.Select(item => new ServiceListItemViewModel
            {
                Name = item.Name,
                Description = item.Description
            }).ToList());
    }
}
