using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.ViewModels.Materials;

namespace PrintingPlatform.Web.Controllers;

public class MaterialsController(PrintingRepository repository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await repository.MaterialsAsync(activeOnly: true);
        return View(items.Select(item => new MaterialListItemViewModel
            {
                Name = item.Name,
                Description = item.Description
            }).ToList());
    }
}
