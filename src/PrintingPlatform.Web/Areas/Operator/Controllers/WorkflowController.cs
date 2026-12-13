using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Operator;
using PrintingPlatform.Web.ViewModels.Orders;

namespace PrintingPlatform.Web.Areas.Operator.Controllers;

[Area("Operator")]
[Authorize(Roles = RoleNames.Operator)]
public sealed class WorkflowController(PrintingRepository repository, PrintingWorkflow workflow) : Controller
{
    public const int ArchivePageSize = 12;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? material, int? service, int page = 1)
    {
        var query = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        return View(new WorkflowDashboardViewModel(
            await repository.BoardAsync(new BoardFilter(query, material, service), page, ArchivePageSize),
            await repository.RequestedMaterialsAsync(),
            await repository.RequestedServicesAsync(),
            query, material, service));
    }

    [HttpGet]
    public async Task<IActionResult> RequestDetails(int id)
    {
        var request = await repository.FindRequestAsync(id);
        return request is null ? NotFound() : View(await RequestViewAsync(request, new QuoteForm()));
    }

    [HttpPost]
    public async Task<IActionResult> StartReview(int id) =>
        RequestStatusResult(id, await workflow.StartReviewAsync(id), "Заявката е отбелязана като „В преглед“.");

    [HttpPost]
    public async Task<IActionResult> Reject(int id) =>
        RequestStatusResult(id, await workflow.RejectAsync(id), "Заявката е отхвърлена.");

    private IActionResult RequestStatusResult(int id, WorkflowResult result, string notice)
    {
        if (result.Outcome == WorkflowOutcome.Succeeded)
        {
            TempData["Notice"] = notice;
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        return result.Outcome == WorkflowOutcome.NotFound
            ? NotFound()
            : this.ErrorPage(StatusCodes.Status409Conflict, result.Error);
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
        return request is null ? NotFound() : View(nameof(RequestDetails), await RequestViewAsync(request, form));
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
            return this.ErrorPage(StatusCodes.Status400BadRequest, "Изберете валиден статус.");
        }

        var result = await workflow.ChangeStatusAsync(id, nextStatus.Value, operatorId);
        if (result.Outcome == WorkflowOutcome.Succeeded)
        {
            TempData["Notice"] = "Статусът на поръчката е обновен.";
        }
        return result.Outcome switch
        {
            WorkflowOutcome.Succeeded => RedirectToAction(nameof(OrderDetails), new { id }),
            WorkflowOutcome.NotFound => NotFound(),
            _ => this.ErrorPage(StatusCodes.Status409Conflict, result.Error)
        };
    }

    private async Task<OperatorRequestViewModel> RequestViewAsync(PrintRequest request, QuoteForm form)
    {
        var sentQuote = await repository.FindQuoteForRequestAsync(request.Id);
        return new OperatorRequestViewModel
        {
            Request = request,
            Offer = form,
            CanQuote = PrintingWorkflow.CanQuote(request),
            CanStartReview = PrintingWorkflow.CanStartReview(request),
            CanReject = PrintingWorkflow.CanReject(request),
            SentQuote = sentQuote,
            OrderId = sentQuote is null ? null : await repository.FindOrderIdByQuoteAsync(sentQuote.Id)
        };
    }
}
