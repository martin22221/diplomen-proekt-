using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services.Interfaces;

namespace PrintingPlatform.Web.Services;

public class OrderWorkflow : IOrderWorkflow
{
    public bool CanTransition(OrderStatus currentStatus, OrderStatus nextStatus)
    {
        switch (currentStatus)
        {
            case OrderStatus.Confirmed:
                return nextStatus == OrderStatus.InProduction
                    || nextStatus == OrderStatus.Cancelled;

            case OrderStatus.InProduction:
                return nextStatus == OrderStatus.Ready;

            case OrderStatus.Ready:
                return nextStatus == OrderStatus.Completed;

            default:
                // Приключена или отказана поръчка не може да бъде отворена отново.
                return false;
        }
    }

    public bool CanAcceptQuote(Quote quote, DateTimeOffset currentTime)
    {
        if (quote.TotalPrice <= 0)
        {
            return false;
        }

        if (quote.ValidUntil <= currentTime)
        {
            return false;
        }

        return quote.PrintRequest.Status == RequestStatus.Quoted;
    }
}
