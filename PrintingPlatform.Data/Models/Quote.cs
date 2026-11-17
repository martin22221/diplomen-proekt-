using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class Quote
{
    public int Id { get; set; }
    public int PrintRequestId { get; set; }
    public PrintRequest PrintRequest { get; set; } = null!;

    [Range(typeof(decimal), "0.01", "999999.99")]
    public decimal TotalPrice { get; set; }
    [Required, MaxLength(3)]
    public string Currency { get; set; } = "EUR";

    [Range(1, 365)]
    public int ProductionDays { get; set; }
    public DateTimeOffset ValidUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
