using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using Xunit;

namespace PrintingPlatform.Tests.Services;

public class OrderWorkflowTests
{
    private readonly OrderWorkflow _workflow = new OrderWorkflow();

    [Theory]
    [InlineData(OrderStatus.Confirmed, OrderStatus.InProduction, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.InProduction, OrderStatus.Ready, true)]
    [InlineData(OrderStatus.Ready, OrderStatus.Completed, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Completed, false)]
    [InlineData(OrderStatus.InProduction, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.Completed, OrderStatus.InProduction, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed, false)]
    [InlineData(OrderStatus.Ready, OrderStatus.Ready, false)]
    public void CanTransition_ReturnsExpectedResult(
        OrderStatus currentStatus,
        OrderStatus nextStatus,
        bool expectedResult)
    {
        bool actualResult = _workflow.CanTransition(currentStatus, nextStatus);

        Assert.Equal(expectedResult, actualResult);
    }

    [Theory]
    [InlineData(-1, 10, RequestStatus.Quoted, false)]
    [InlineData(0, 10, RequestStatus.Quoted, false)]
    [InlineData(10, -1, RequestStatus.Quoted, false)]
    [InlineData(10, 0, RequestStatus.Quoted, false)]
    [InlineData(10, 10, RequestStatus.Cancelled, false)]
    [InlineData(10, 10, RequestStatus.Converted, false)]
    [InlineData(10, 10, RequestStatus.Quoted, true)]
    public void CanAcceptQuote_ValidatesPriceExpiryAndStatus(
        int totalPrice,
        int validForMinutes,
        RequestStatus requestStatus,
        bool expectedResult)
    {
        var currentTime = new DateTimeOffset(2026, 10, 20, 6, 0, 0, TimeSpan.Zero);
        var quote = new Quote
        {
            TotalPrice = totalPrice,
            ValidUntil = currentTime.AddMinutes(validForMinutes),
            PrintRequest = new PrintRequest
            {
                Status = requestStatus
            }
        };

        bool actualResult = _workflow.CanAcceptQuote(quote, currentTime);

        Assert.Equal(expectedResult, actualResult);
    }
}
