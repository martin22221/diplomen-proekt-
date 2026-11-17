using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class PrintService
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
