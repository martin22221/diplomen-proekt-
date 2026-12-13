using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data;

public class PrintingRepository(ApplicationDbContext db)
{
    public Task<List<Material>> MaterialsAsync(bool activeOnly) =>
        db.Materials.AsNoTracking()
            .Where(material => !activeOnly || material.IsActive)
            .OrderBy(material => material.Name).ToListAsync();

    public Task<List<PrintService>> ServicesAsync(bool activeOnly) =>
        db.PrintServices.AsNoTracking()
            .Where(service => !activeOnly || service.IsActive)
            .OrderBy(service => service.Name).ToListAsync();

    public Task<Material?> FindMaterialAsync(int id) => db.Materials.FindAsync(id).AsTask();
    public Task<PrintService?> FindServiceAsync(int id) => db.PrintServices.FindAsync(id).AsTask();

    public Task<bool> MaterialNameExistsAsync(string name, int? exceptId) =>
        db.Materials.AnyAsync(item => item.Name == name && item.Id != exceptId);

    public Task<bool> ServiceNameExistsAsync(string name, int? exceptId) =>
        db.PrintServices.AnyAsync(item => item.Name == name && item.Id != exceptId);

    public void Add(Material material) => db.Materials.Add(material);
    public void Add(PrintService service) => db.PrintServices.Add(service);

    public Task<bool> CanUseCatalogAsync(int materialId, int serviceId) =>
        db.Materials.Where(material => material.Id == materialId && material.IsActive)
            .AnyAsync(material => db.PrintServices.Any(service => service.Id == serviceId && service.IsActive));

    public Task<List<PrintRequest>> RequestsAsync(string? customerId = null, bool includeCatalog = false)
    {
        var requests = db.PrintRequests.AsNoTracking()
            .Where(request => customerId == null || request.CustomerId == customerId);
        if (includeCatalog)
        {
            requests = requests.Include(request => request.Material).Include(request => request.PrintService)
                .Include(request => request.Files);
        }

        return requests.OrderByDescending(request => request.CreatedAt).ToListAsync();
    }

    private static readonly RequestStatus[] ArchivedRequestStatuses =
        [RequestStatus.Converted, RequestStatus.Rejected, RequestStatus.Cancelled];

    private static readonly OrderStatus[] ArchivedOrderStatuses = [OrderStatus.Completed, OrderStatus.Cancelled];

    // Операторското табло: филтрите, бройките и страниците на архива се изчисляват в базата.
    // Активната работа се показва цялата, а архивът, който расте с времето, се показва на страници.
    public async Task<BoardPage> BoardAsync(BoardFilter filter, int page, int pageSize)
    {
        var requests = FilteredRequests(filter);
        var orders = FilteredOrders(filter);

        var activeRequests = await WithCatalog(requests.Where(request => !ArchivedRequestStatuses.Contains(request.Status)))
            .OrderByDescending(request => request.CreatedAt).ThenByDescending(request => request.Id).ToListAsync();
        var activeOrders = await WithCatalog(orders.Where(order => !ArchivedOrderStatuses.Contains(order.Status)))
            .OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id).ToListAsync();

        // Архивът съдържа два вида записи. Обединяват се в една подредена последователност (UNION ALL),
        // за да се режат страниците в базата със стабилна подредба: дата, вид, номер.
        var archive = requests.Where(request => ArchivedRequestStatuses.Contains(request.Status))
            .Select(request => new { Kind = 0, request.Id, request.CreatedAt })
            .Concat(orders.Where(order => ArchivedOrderStatuses.Contains(order.Status))
                .Select(order => new { Kind = 1, order.Id, order.CreatedAt }));

        int archiveCount = await archive.CountAsync();
        int pageCount = Math.Max(1, (archiveCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pageCount);
        var keys = await archive.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Kind)
            .ThenByDescending(item => item.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var requestIds = keys.Where(key => key.Kind == 0).Select(key => key.Id).ToList();
        var orderIds = keys.Where(key => key.Kind == 1).Select(key => key.Id).ToList();
        var archivedRequests = await WithCatalog(db.PrintRequests.AsNoTracking().Where(request => requestIds.Contains(request.Id)))
            .ToDictionaryAsync(request => request.Id);
        var archivedOrders = await WithCatalog(db.Orders.AsNoTracking().Where(order => orderIds.Contains(order.Id)))
            .ToDictionaryAsync(order => order.Id);
        var archivePage = keys.Select(key => key.Kind == 0
                ? (archivedRequests[key.Id], (Order?)null)
                : (archivedOrders[key.Id].Quote.PrintRequest, archivedOrders[key.Id]))
            .ToList();

        return new BoardPage(activeRequests, activeOrders, archivePage,
            await requests.CountAsync(), await orders.CountAsync(), archiveCount, page, pageCount);
    }

    private IQueryable<PrintRequest> FilteredRequests(BoardFilter filter)
    {
        int? number = ParseRecordNumber(filter.Search);
        return db.PrintRequests.AsNoTracking()
            .Where(request => (filter.MaterialId == null || request.MaterialId == filter.MaterialId) &&
                (filter.ServiceId == null || request.PrintServiceId == filter.ServiceId) &&
                (filter.Search == null || request.Title.Contains(filter.Search) || request.Id == number));
    }

    private IQueryable<Order> FilteredOrders(BoardFilter filter)
    {
        int? number = ParseRecordNumber(filter.Search);
        return db.Orders.AsNoTracking()
            .Where(order => (filter.MaterialId == null || order.Quote.PrintRequest.MaterialId == filter.MaterialId) &&
                (filter.ServiceId == null || order.Quote.PrintRequest.PrintServiceId == filter.ServiceId) &&
                (filter.Search == null || order.Quote.PrintRequest.Title.Contains(filter.Search) || order.Id == number));
    }

    private static IQueryable<PrintRequest> WithCatalog(IQueryable<PrintRequest> requests) =>
        requests.Include(request => request.Material).Include(request => request.PrintService)
            .Include(request => request.Files);

    private static IQueryable<Order> WithCatalog(IQueryable<Order> orders) =>
        orders.Include(order => order.Quote.PrintRequest.Material)
            .Include(order => order.Quote.PrintRequest.PrintService)
            .Include(order => order.Quote.PrintRequest.Files);

    public async Task<List<(int Id, string Name)>> RequestedMaterialsAsync() =>
        (await db.PrintRequests.Select(request => new { request.MaterialId, request.Material.Name })
            .Distinct().OrderBy(item => item.Name).ToListAsync())
        .Select(item => (item.MaterialId, item.Name)).ToList();

    public async Task<List<(int Id, string Name)>> RequestedServicesAsync() =>
        (await db.PrintRequests.Select(request => new { request.PrintServiceId, request.PrintService.Name })
            .Distinct().OrderBy(item => item.Name).ToListAsync())
        .Select(item => (item.PrintServiceId, item.Name)).ToList();

    private static int? ParseRecordNumber(string? search) =>
        int.TryParse(search?.TrimStart('#', '№').Trim(), out int number) ? number : null;

    public Task<Quote?> FindQuoteForRequestAsync(int requestId) =>
        db.Quotes.AsNoTracking().SingleOrDefaultAsync(quote => quote.PrintRequestId == requestId);

    public Task<PrintRequest?> FindRequestAsync(int id, string? customerId = null) =>
        db.PrintRequests.Include(request => request.Files)
            .Include(request => request.Material).Include(request => request.PrintService)
            .SingleOrDefaultAsync(request => request.Id == id &&
                (customerId == null || request.CustomerId == customerId));

    public Task<ModelFile?> FindFileAsync(int id, string? customerId = null) =>
        db.ModelFiles.AsNoTracking().SingleOrDefaultAsync(file => file.Id == id &&
            (customerId == null || file.PrintRequest.CustomerId == customerId));

    public Task<List<Quote>> QuotesAsync(string customerId) =>
        db.Quotes.AsNoTracking().Include(quote => quote.PrintRequest)
            .Where(quote => quote.PrintRequest.CustomerId == customerId)
            .OrderByDescending(quote => quote.CreatedAt).ToListAsync();

    public Task<Quote?> FindQuoteAsync(int id, string customerId, bool includeProject = false)
    {
        var quotes = db.Quotes.Include(quote => quote.PrintRequest).AsQueryable();
        if (includeProject)
        {
            quotes = quotes.Include(quote => quote.PrintRequest.Material)
                .Include(quote => quote.PrintRequest.PrintService).Include(quote => quote.PrintRequest.Files);
        }

        return quotes.SingleOrDefaultAsync(quote => quote.Id == id && quote.PrintRequest.CustomerId == customerId);
    }

    public Task<List<Order>> OrdersAsync(string? customerId = null) =>
        db.Orders.AsNoTracking()
            .Include(order => order.Quote.PrintRequest.Material)
            .Include(order => order.Quote.PrintRequest.PrintService)
            .Include(order => order.Quote.PrintRequest.Files)
            .Where(order => customerId == null ||
            order.Quote.PrintRequest.CustomerId == customerId)
            .OrderByDescending(order => order.CreatedAt).ToListAsync();

    public Task<Order?> FindOrderAsync(int id, string? customerId = null) =>
        db.Orders.Include(order => order.Quote).ThenInclude(quote => quote.PrintRequest)
            .Include(order => order.History).ThenInclude(history => history.ChangedBy)
            .SingleOrDefaultAsync(order => order.Id == id &&
                (customerId == null || order.Quote.PrintRequest.CustomerId == customerId));

    // Без customerId търсенето е за оператора, който вижда всички поръчки.
    public Task<int?> FindOrderIdByQuoteAsync(int quoteId, string? customerId = null) =>
        db.Orders.Where(order => order.QuoteId == quoteId &&
                (customerId == null || order.Quote.PrintRequest.CustomerId == customerId))
            .Select(order => (int?)order.Id).SingleOrDefaultAsync();

    public Task<List<int>> AcceptedQuoteIdsAsync(string customerId) =>
        db.Orders.Where(order => order.Quote.PrintRequest.CustomerId == customerId)
            .Select(order => order.QuoteId).ToListAsync();

    public void Add(PrintRequest request) => db.PrintRequests.Add(request);
    public void Add(Quote quote) => db.Quotes.Add(quote);
    public void Add(Order order) => db.Orders.Add(order);

    public Task SaveAsync() => db.SaveChangesAsync();

    public async Task<bool> TrySaveWorkflowAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception.InnerException))
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    // SQL Server: 2601/2627. SQLite (тестовата база): разширени кодове 2067 (UNIQUE) и 1555 (PRIMARY KEY).
    // SQLite се разпознава по името на свойството, за да не зависи Data проектът от пакета на SQLite.
    private static bool IsUniqueViolation(Exception? exception) => exception switch
    {
        SqlException { Number: 2601 or 2627 } => true,
        DbException other => other.GetType().GetProperty("SqliteExtendedErrorCode")?.GetValue(other) is 2067 or 1555,
        _ => false
    };
}
