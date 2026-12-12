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
            .Include(order => order.History)
            .SingleOrDefaultAsync(order => order.Id == id &&
                (customerId == null || order.Quote.PrintRequest.CustomerId == customerId));

    public Task<int?> FindOrderIdByQuoteAsync(int quoteId, string customerId) =>
        db.Orders.Where(order => order.QuoteId == quoteId && order.Quote.PrintRequest.CustomerId == customerId)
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
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
