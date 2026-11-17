using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class OrderStatusHistory
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus Status { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public string ChangedById { get; set; } = string.Empty;

    public ApplicationUser ChangedBy { get; set; } = null!;
}
