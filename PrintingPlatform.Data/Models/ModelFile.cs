using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class ModelFile
{
    public int Id { get; set; }
    public int PrintRequestId { get; set; }
    public PrintRequest PrintRequest { get; set; } = null!;

    [Required, MaxLength(200)]
    public string OriginalName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string StorageKey { get; set; } = string.Empty;

    [Range(1, 20971520)]
    public long SizeBytes { get; set; }
}
