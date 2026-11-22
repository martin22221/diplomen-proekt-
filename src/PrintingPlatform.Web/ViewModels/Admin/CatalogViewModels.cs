using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PrintingPlatform.Web.Services;

namespace PrintingPlatform.Web.ViewModels.Admin;

public sealed record CatalogListViewModel(CatalogKind Kind, IReadOnlyList<CatalogEntry> Items);

public sealed class CatalogForm
{
    [BindNever]
    public CatalogKind Kind { get; set; }

    [BindNever]
    public int? Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Активен запис")]
    public bool IsActive { get; set; } = true;
}
