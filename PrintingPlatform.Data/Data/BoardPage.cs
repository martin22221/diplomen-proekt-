using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data;

// Филтри на операторското табло: текст или номер, материал и услуга.
public sealed record BoardFilter(string? Search, int? MaterialId, int? ServiceId);

// Една страница от таблото. Активните заявки и поръчки са пълни, архивът е само текущата страница.
// RequestCount и OrderCount са общите бройки според филтрите, а не само за страницата.
public sealed record BoardPage(
    IReadOnlyList<PrintRequest> ActiveRequests,
    IReadOnlyList<Order> ActiveOrders,
    IReadOnlyList<(PrintRequest Request, Order? Order)> Archive,
    int RequestCount,
    int OrderCount,
    int ArchiveCount,
    int Page,
    int PageCount);
