using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PrintingPlatform.Web.ViewModels.Requests;

public sealed class NewRequestViewModel
{
    [Required, StringLength(120)]
    [Display(Name = "Заглавие")]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    [Display(Name = "Материал")]
    public int MaterialId { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Услуга")]
    public int ServiceId { get; set; }

    [Range(1, 1000)]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    [Required, StringLength(40)]
    [Display(Name = "Цвят")]
    public string Color { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    [Required]
    [Display(Name = "3D модел (.stl)")]
    public IFormFile? ModelFile { get; set; }

    [BindNever]
    public IReadOnlyList<SelectListItem> Materials { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Services { get; set; } = [];
}
