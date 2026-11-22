using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Operator;
using PrintingPlatform.Web.ViewModels.Orders;

namespace PrintingPlatform.Web.Areas.Operator.Controllers;

[Area("Operator")]
[Authorize(Roles = RoleNames.Operator)]
public sealed class WorkflowController(PrintingRepository repository, PrintingWorkflow workflow) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(new WorkflowDashboardViewModel(await repository.RequestsAsync(), await repository.OrdersAsync()));
    }

    [HttpGet]
    public async Task<IActionResult> RequestDetails(int id)
    {
        var request = await repository.FindRequestAsync(id);
        return request is null ? NotFound() : View(RequestView(request, new QuoteForm()));
    }

    [HttpPost]
    public async Task<IActionResult> Quote(int id, [Bind(Prefix = "Offer")] QuoteForm form)
    {
        if (ModelState.IsValid)
        {
            if (!decimal.TryParse(form.TotalPrice.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out decimal price))
            {
                ModelState.AddModelError("Offer.TotalPrice", "Въведете цена като число с до два десетични знака.");
            }
            else
            {
                var result = await workflow.SendQuoteAsync(id,
                    new QuoteDraft(price, form.ProductionDays, form.ValidForDays, form.Notes));
                if (result.Outcome == WorkflowOutcome.Succeeded)
                {
                    TempData["Notice"] = "Офертата е изпратена.";
                    return RedirectToAction(nameof(RequestDetails), new { id });
                }

                if (result.Outcome == WorkflowOutcome.Conflict)
                {
                    Response.StatusCode = StatusCodes.Status409Conflict;
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "Заявката не е намерена.");
            }
        }

        var request = await repository.FindRequestAsync(id);
        return request is null ? NotFound() : View(nameof(RequestDetails), RequestView(request, form));
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await repository.FindOrderAsync(id);
        return order is null
            ? NotFound()
            : View("/Views/Orders/Details.cshtml", new OrderDetailsViewModel(order, workflow.NextStatuses(order.Status).ToList()));
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus? nextStatus)
    {
        var operatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (operatorId is null)
        {
            return Forbid();
        }

        if (!ModelState.IsValid || !nextStatus.HasValue)
        {
            return BadRequest("Изберете валиден статус.");
        }

        var result = await workflow.ChangeStatusAsync(id, nextStatus.Value, operatorId);
        return result.Outcome switch
        {
            WorkflowOutcome.Succeeded => RedirectToAction(nameof(OrderDetails), new { id }),
            WorkflowOutcome.NotFound => NotFound(),
            _ => Conflict(result.Error)
        };
    }

    private static OperatorRequestViewModel RequestView(PrintRequest request, QuoteForm form) =>
        new() { Request = request, Offer = form, CanQuote = PrintingWorkflow.CanQuote(request) };
}
