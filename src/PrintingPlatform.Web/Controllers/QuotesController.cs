using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Quotes;

namespace PrintingPlatform.Web.Controllers;

[Authorize(Policy = AccessPolicies.Customer)]
public class QuotesController(PrintingRepository repository, PrintingWorkflow workflow) : Controller
{
    private string CustomerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var quotes = await repository.QuotesAsync(CustomerId);
        return View(quotes.Select(item => new QuoteListItemViewModel
        {
            Id = item.Id,
            TotalPrice = item.TotalPrice,
            Currency = item.Currency
        }).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var quote = await repository.FindQuoteAsync(id, CustomerId);
        if (quote is null)
        {
            return NotFound();
        }

        ViewBag.CanAccept = workflow.CanAcceptQuote(quote);
        ViewBag.OrderId = await repository.FindOrderIdByQuoteAsync(id, CustomerId);
        return View(quote);
    }

    [HttpPost]
    public async Task<IActionResult> Accept(int id)
    {
        var result = await workflow.AcceptQuoteAsync(id, CustomerId);
        return result.Outcome switch
        {
            WorkflowOutcome.Succeeded => RedirectToAction("Details", "Orders", new { id = result.Id }),
            WorkflowOutcome.NotFound => NotFound(),
            _ => Conflict(result.Error)
        };
    }
}
