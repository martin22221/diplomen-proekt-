using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Admin;

namespace PrintingPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleNames.Administrator)]
public sealed class CatalogController(CatalogEditor catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CatalogKind kind)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind))
        {
            return BadRequest();
        }

        return View(new CatalogListViewModel(kind, await catalog.ListAsync(kind)));
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromQuery] CatalogKind? kind, int? id)
    {
        if (!ModelState.IsValid || kind is not { } catalogKind || !Enum.IsDefined(catalogKind))
        {
            return BadRequest();
        }

        var form = new CatalogForm { Kind = catalogKind, Id = id };
        if (id.HasValue)
        {
            var item = await catalog.FindAsync(catalogKind, id.Value);
            if (item is null)
            {
                return NotFound();
            }

            form.Name = item.Name;
            form.Description = item.Description;
            form.IsActive = item.IsActive;
        }

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromQuery] CatalogKind? kind, [FromRoute] int? id, CatalogForm form)
    {
        if (kind is not { } catalogKind || !Enum.IsDefined(catalogKind) ||
            ModelState.GetFieldValidationState(nameof(id)) == ModelValidationState.Invalid)
        {
            return BadRequest();
        }

        form.Kind = catalogKind;
        form.Id = id;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = await catalog.SaveAsync(catalogKind, id, form.Name, form.Description, form.IsActive);
        if (result.Outcome == WorkflowOutcome.Succeeded)
        {
            return RedirectToAction(nameof(Index), new { kind = catalogKind });
        }

        if (result.Outcome == WorkflowOutcome.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(string.Empty, result.Error!);
        return View(form);
    }
}
