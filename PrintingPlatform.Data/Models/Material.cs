using System.ComponentModel.DataAnnotations;

namespace PrintingPlatform.Web.Models;

public class Material
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
