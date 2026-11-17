using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Services.Interfaces;

public interface IOrderWorkflow
{
    bool CanTransition(OrderStatus currentStatus, OrderStatus nextStatus);

    bool CanAcceptQuote(Quote quote, DateTimeOffset currentTime);
}
