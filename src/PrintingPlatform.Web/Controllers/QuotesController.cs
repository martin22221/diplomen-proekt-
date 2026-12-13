using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.ViewModels.Quotes;

namespace PrintingPlatform.Web.Controllers;

[Authorize(Policy = AccessPolicies.Customer)]
public class QuotesController(PrintingRepository repository, PrintingWorkflow workflow, TimeProvider clock) : Controller
{
    private string CustomerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var quotes = await repository.QuotesAsync(CustomerId);
        var acceptedIds = (await repository.AcceptedQuoteIdsAsync(CustomerId)).ToHashSet();
        var now = clock.GetUtcNow();
        return View(quotes.Select(item => new QuoteListItemViewModel
        {
            Id = item.Id,
            Title = item.PrintRequest.Title,
            State = State(item, acceptedIds.Contains(item.Id), now),
            TotalPrice = item.TotalPrice,
            Currency = item.Currency
        }).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var quote = await repository.FindQuoteAsync(id, CustomerId, includeProject: true);
        if (quote is null)
        {
            return NotFound();
        }

        var orderId = await repository.FindOrderIdByQuoteAsync(id, CustomerId);
        return View(new QuoteDetailsViewModel(quote, orderId, State(quote, orderId.HasValue, clock.GetUtcNow())));
    }

    private QuoteState State(Quote quote, bool accepted, DateTimeOffset now)
    {
        if (accepted)
        {
            return QuoteState.Accepted;
        }

        if (quote.ValidUntil <= now)
        {
            return QuoteState.Expired;
        }

        return workflow.CanAcceptQuote(quote, now) ? QuoteState.Valid : QuoteState.Unavailable;
    }

    [HttpPost]
    public async Task<IActionResult> Accept(int id)
    {
        var result = await workflow.AcceptQuoteAsync(id, CustomerId);
        return result.Outcome switch
        {
            WorkflowOutcome.Succeeded => RedirectToAction("Details", "Orders", new { id = result.Id }),
            WorkflowOutcome.NotFound => NotFound(),
            _ => this.ErrorPage(StatusCodes.Status409Conflict, result.Error)
        };
    }
}
