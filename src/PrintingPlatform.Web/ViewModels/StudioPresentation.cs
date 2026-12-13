using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.ViewModels.Quotes;

namespace PrintingPlatform.Web.ViewModels;

public sealed record PreviewModel(string Key, string Label, string? Source = null, string? Fallback = null,
    string? DownloadName = null, string? Color = null, bool IsUpload = false);

public sealed record ThumbnailModel(int? FileId, string? Color = null);

public static class StudioPresentation
{
    public const string Sample = "~/models/studio-flange.stl";
    public const string SampleImage = "~/models/studio-flange.png";

    // В базата времената са в UTC. Показват се в часовата зона на студиото (София),
    // включително с лятното часово време.
    private static readonly TimeZoneInfo StudioZone = FindStudioZone();

    public static string StudioTime(this DateTimeOffset value, string format = "dd.MM.yyyy HH:mm") =>
        TimeZoneInfo.ConvertTime(value, StudioZone).ToString(format);

    private static TimeZoneInfo FindStudioZone()
    {
        // IANA име (Linux и съвременен Windows), после Windows име, накрая UTC като резервен вариант.
        foreach (string id in new[] { "Europe/Sofia", "FLE Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }

    public static string Label(this RequestStatus status) => status switch
    {
        RequestStatus.Submitted => "Подадена",
        RequestStatus.UnderReview => "В преглед",
        RequestStatus.Quoted => "Изпратена оферта",
        RequestStatus.Converted => "Създадена поръчка",
        RequestStatus.Rejected => "Отхвърлена",
        RequestStatus.Cancelled => "Отменена",
        _ => "Неизвестен статус"
    };

    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.Confirmed => "Потвърдена",
        OrderStatus.InProduction => "В изработка",
        OrderStatus.Ready => "Готова",
        OrderStatus.Completed => "Приключена",
        OrderStatus.Cancelled => "Отменена",
        _ => "Неизвестен статус"
    };

    public static string Label(this QuoteState state) => state switch
    {
        QuoteState.Valid => "Валидна",
        QuoteState.Expired => "Изтекла",
        QuoteState.Accepted => "Приета",
        _ => "Недостъпна"
    };
}
