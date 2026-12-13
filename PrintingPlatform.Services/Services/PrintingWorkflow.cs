using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services.Interfaces;

namespace PrintingPlatform.Web.Services;

public sealed record RequestDraft(string Title, int MaterialId, int ServiceId, int Quantity, string Color, string? Notes);
public sealed record QuoteDraft(decimal TotalPrice, int ProductionDays, int ValidForDays, string? Notes);

public sealed class PrintingWorkflow(PrintingRepository repository, IOrderWorkflow rules, ModelFileStorage files, TimeProvider clock)
{
    public async Task<WorkflowResult> SubmitAsync(string customerId, RequestDraft draft, string fileName,
        Stream source, CancellationToken cancellationToken)
    {
        string title = draft.Title.Trim();
        string color = draft.Color.Trim();
        string notes = draft.Notes?.Trim() ?? string.Empty;
        if (title.Length is 0 or > 120 || color.Length is 0 or > 40 || notes.Length > 2000 ||
            draft.Quantity is < 1 or > 1000)
        {
            return WorkflowResult.Invalid("Въведете валидни заглавие, цвят и количество от 1 до 1000.");
        }

        if (!await repository.CanUseCatalogAsync(draft.MaterialId, draft.ServiceId))
        {
            return WorkflowResult.Invalid("Изберете активни материал и услуга.");
        }

        var file = await files.SaveStlAsync(fileName, source, cancellationToken);
        if (file is null)
        {
            return WorkflowResult.InvalidModelFile("Качете валиден ASCII или binary STL файл с размер до 20 MB.");
        }

        var request = new PrintRequest
        {
            CustomerId = customerId,
            Title = title,
            MaterialId = draft.MaterialId,
            PrintServiceId = draft.ServiceId,
            Quantity = draft.Quantity,
            Color = color,
            Notes = notes,
            Status = RequestStatus.Submitted,
            CreatedAt = clock.GetUtcNow(),
            Files = [file]
        };

        try
        {
            repository.Add(request);
            await repository.SaveAsync();
        }
        catch
        {
            files.RemoveNewFile(file.StorageKey);
            throw;
        }

        return WorkflowResult.Success(request.Id);
    }

    public async Task<WorkflowResult> SendQuoteAsync(int requestId, QuoteDraft draft)
    {
        string notes = draft.Notes?.Trim() ?? string.Empty;
        if (draft.TotalPrice is < 0.01m or > 999999.99m || decimal.Round(draft.TotalPrice, 2) != draft.TotalPrice ||
            draft.ProductionDays is < 1 or > 365 || draft.ValidForDays is < 1 or > 365 || notes.Length > 2000)
        {
            return WorkflowResult.Invalid("Въведете валидни цена с до два десетични знака, срок и валидност.");
        }

        var request = await repository.FindRequestAsync(requestId);
        if (request is null)
        {
            return WorkflowResult.Missing();
        }

        if (!CanQuote(request))
        {
            return WorkflowResult.Conflict("Заявката вече е обработена.");
        }

        var now = clock.GetUtcNow();
        var quote = new Quote
        {
            PrintRequestId = request.Id,
            TotalPrice = draft.TotalPrice,
            ProductionDays = draft.ProductionDays,
            ValidUntil = now.AddDays(draft.ValidForDays),
            CreatedAt = now,
            Notes = notes
        };

        request.Status = RequestStatus.Quoted;
        repository.Add(quote);
        return await repository.TrySaveWorkflowAsync()
            ? WorkflowResult.Success(quote.Id)
            : WorkflowResult.Conflict("Заявката вече е обработена.");
    }

    public static bool CanQuote(PrintRequest request) =>
        request.Status is RequestStatus.Submitted or RequestStatus.UnderReview;

    // Операторът отбелязва, че е започнал да преглежда новата заявка.
    public static bool CanStartReview(PrintRequest request) => request.Status == RequestStatus.Submitted;

    // Операторът отхвърля заявка, която още не е офертирана.
    public static bool CanReject(PrintRequest request) => CanQuote(request);

    // Клиентът може да отмени заявката, докато не е приел офертата. След това вече има поръчка.
    public static bool CanCancel(PrintRequest request) =>
        request.Status is RequestStatus.Submitted or RequestStatus.UnderReview or RequestStatus.Quoted;

    public Task<WorkflowResult> StartReviewAsync(int requestId) =>
        ChangeRequestStatusAsync(requestId, null, CanStartReview, RequestStatus.UnderReview);

    public Task<WorkflowResult> RejectAsync(int requestId) =>
        ChangeRequestStatusAsync(requestId, null, CanReject, RequestStatus.Rejected);

    public Task<WorkflowResult> CancelAsync(int requestId, string customerId) =>
        ChangeRequestStatusAsync(requestId, customerId, CanCancel, RequestStatus.Cancelled);

    private async Task<WorkflowResult> ChangeRequestStatusAsync(int requestId, string? customerId,
        Func<PrintRequest, bool> isAllowed, RequestStatus nextStatus)
    {
        var request = await repository.FindRequestAsync(requestId, customerId);
        if (request is null)
        {
            return WorkflowResult.Missing();
        }

        if (!isAllowed(request))
        {
            return WorkflowResult.Conflict("Заявката вече е обработена и статусът ѝ не може да бъде променен.");
        }

        request.Status = nextStatus;
        return await repository.TrySaveWorkflowAsync()
            ? WorkflowResult.Success(request.Id)
            : WorkflowResult.Conflict("Заявката е променена. Отворете я отново.");
    }

    public bool CanAcceptQuote(Quote quote, DateTimeOffset? asOf = null) =>
        rules.CanAcceptQuote(quote, asOf ?? clock.GetUtcNow());

    public async Task<WorkflowResult> AcceptQuoteAsync(int quoteId, string customerId)
    {
        var quote = await repository.FindQuoteAsync(quoteId, customerId);
        if (quote is null)
        {
            return WorkflowResult.Missing();
        }

        int? existing = await repository.FindOrderIdByQuoteAsync(quoteId, customerId);
        if (existing.HasValue)
        {
            return WorkflowResult.Success(existing.Value);
        }

        var now = clock.GetUtcNow();
        if (!rules.CanAcceptQuote(quote, now))
        {
            return WorkflowResult.Conflict("Офертата е изтекла или вече не може да бъде приета.");
        }

        var order = new Order
        {
            QuoteId = quote.Id,
            Status = OrderStatus.Confirmed,
            AgreedTotal = quote.TotalPrice,
            Currency = quote.Currency,
            CreatedAt = now,
            History = [CreateHistory(OrderStatus.Confirmed, customerId, now)]
        };
        quote.PrintRequest.Status = RequestStatus.Converted;
        repository.Add(order);

        if (await repository.TrySaveWorkflowAsync())
        {
            return WorkflowResult.Success(order.Id);
        }

        existing = await repository.FindOrderIdByQuoteAsync(quoteId, customerId);
        return existing.HasValue
            ? WorkflowResult.Success(existing.Value)
            : WorkflowResult.Conflict("Офертата е променена. Отворете я отново.");
    }

    public IEnumerable<OrderStatus> NextStatuses(OrderStatus currentStatus) =>
        Enum.GetValues<OrderStatus>().Where(status => rules.CanTransition(currentStatus, status));

    public async Task<WorkflowResult> ChangeStatusAsync(int orderId, OrderStatus nextStatus, string operatorId)
    {
        var order = await repository.FindOrderAsync(orderId);
        if (order is null)
        {
            return WorkflowResult.Missing();
        }

        if (!rules.CanTransition(order.Status, nextStatus))
        {
            return WorkflowResult.Conflict("Преходът между тези статуси не е разрешен.");
        }

        order.Status = nextStatus;
        order.History.Add(CreateHistory(nextStatus, operatorId, clock.GetUtcNow()));
        return await repository.TrySaveWorkflowAsync()
            ? WorkflowResult.Success(order.Id)
            : WorkflowResult.Conflict("Поръчката е променена. Отворете я отново.");
    }

    private static OrderStatusHistory CreateHistory(OrderStatus status, string actorId, DateTimeOffset now) =>
        new() { Status = status, ChangedById = actorId, ChangedAt = now };
}
