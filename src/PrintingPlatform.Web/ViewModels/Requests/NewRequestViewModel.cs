using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PrintingPlatform.Web.ViewModels.Requests;

public sealed class NewRequestViewModel
{
    [Required(ErrorMessage = "Въведете заглавие."), StringLength(120, ErrorMessage = "Заглавието може да бъде до 120 знака.")]
    [Display(Name = "Заглавие")]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Изберете материал.")]
    [Display(Name = "Материал")]
    public int MaterialId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете услуга.")]
    [Display(Name = "Услуга")]
    public int ServiceId { get; set; }

    [Range(1, 1000, ErrorMessage = "Въведете количество от 1 до 1000.")]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    [Required(ErrorMessage = "Въведете цвят."), StringLength(40, ErrorMessage = "Цветът може да бъде до 40 знака.")]
    [Display(Name = "Цвят")]
    public string Color { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Бележките могат да бъдат до 2000 знака.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "Изберете STL файл.")]
    [Display(Name = "3D модел (.stl)")]
    public IFormFile? ModelFile { get; set; }

    [BindNever]
    public IReadOnlyList<SelectListItem> Materials { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Services { get; set; } = [];
}
