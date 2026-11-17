using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class PrintRequest
{
    public int Id { get; set; }

    [Required]
    public string CustomerId { get; set; } = string.Empty;

    public ApplicationUser Customer { get; set; } = null!;

    public int PrintServiceId { get; set; }

    public PrintService PrintService { get; set; } = null!;

    public int MaterialId { get; set; }

    public Material Material { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Color { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ModelFile> Files { get; set; } = new List<ModelFile>();
}
