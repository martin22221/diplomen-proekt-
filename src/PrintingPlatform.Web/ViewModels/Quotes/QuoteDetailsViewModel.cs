using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.ViewModels.Quotes;

public enum QuoteState { Valid, Expired, Accepted, Unavailable }

public sealed record QuoteDetailsViewModel(Quote Quote, int? OrderId, QuoteState State);
