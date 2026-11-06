using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class Order
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public Quote Quote { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.Confirmed;

    public decimal AgreedTotal { get; set; }
    [Required, MaxLength(3)]
    public string Currency { get; set; } = "EUR";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<OrderStatusHistory> History { get; set; } = new List<OrderStatusHistory>();
}
