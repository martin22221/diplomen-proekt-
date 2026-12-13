using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Requests;

namespace PrintingPlatform.Web.Controllers;

[Authorize(Policy = AccessPolicies.Customer)]
public class RequestsController(PrintingRepository repository, PrintingWorkflow workflow) : Controller
{
    private string CustomerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var requests = await repository.RequestsAsync(CustomerId, includeCatalog: true);
        return View(requests.Select(item => new PrintRequestListItemViewModel
        {
            Id = item.Id,
            Title = item.Title,
            MaterialName = item.Material.Name,
            ServiceName = item.PrintService.Name,
            Quantity = item.Quantity,
            FileId = item.Files.OrderBy(file => file.Id).FirstOrDefault()?.Id,
            Color = item.Color,
            Status = item.Status
        }).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var request = await repository.FindRequestAsync(id, CustomerId);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await workflow.CancelAsync(id, CustomerId);
        if (result.Outcome == WorkflowOutcome.Succeeded)
        {
            TempData["Notice"] = "Заявката е отменена.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return result.Outcome == WorkflowOutcome.NotFound
            ? NotFound()
            : this.ErrorPage(StatusCodes.Status409Conflict, result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new NewRequestViewModel();
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [RequestSizeLimit(ModelFileStorage.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ModelFileStorage.MaxRequestBytes)]
    public async Task<IActionResult> Create(NewRequestViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid && model.ModelFile is not null)
        {
            await using var stream = model.ModelFile.OpenReadStream();
            var result = await workflow.SubmitAsync(CustomerId,
                new RequestDraft(model.Title, model.MaterialId, model.ServiceId, model.Quantity, model.Color, model.Notes),
                model.ModelFile.FileName, stream, cancellationToken);
            if (result.Outcome == WorkflowOutcome.Succeeded)
            {
                return RedirectToAction(nameof(Details), new { id = result.Id });
            }

            ModelState.AddModelError(result.Outcome == WorkflowOutcome.InvalidModelFile ? nameof(model.ModelFile) : string.Empty,
                result.Error!);
        }

        await LoadOptionsAsync(model);
        if (model.MaterialId > 0 && !model.Materials.Any(item => item.Value == model.MaterialId.ToString()))
        {
            ModelState.AddModelError(nameof(model.MaterialId), "Изберете активен материал.");
        }

        if (model.ServiceId > 0 && !model.Services.Any(item => item.Value == model.ServiceId.ToString()))
        {
            ModelState.AddModelError(nameof(model.ServiceId), "Изберете активна услуга.");
        }

        return View(model);
    }

    private async Task LoadOptionsAsync(NewRequestViewModel model)
    {
        model.Materials = (await repository.MaterialsAsync(activeOnly: true))
            .Select(material => new SelectListItem(material.Name, material.Id.ToString())).ToList();
        model.Services = (await repository.ServicesAsync(activeOnly: true))
            .Select(service => new SelectListItem(service.Name, service.Id.ToString())).ToList();
    }
}
