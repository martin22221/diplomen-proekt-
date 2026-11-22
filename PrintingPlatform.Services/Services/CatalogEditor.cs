using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Services;

public enum CatalogKind
{
    Material,
    Service
}

public sealed record CatalogEntry(int Id, string Name, string Description, bool IsActive);

public sealed class CatalogEditor(PrintingRepository repository)
{
    public async Task<IReadOnlyList<CatalogEntry>> ListAsync(CatalogKind kind) =>
        kind == CatalogKind.Material
            ? (await repository.MaterialsAsync(activeOnly: false)).Select(Map).ToList()
            : (await repository.ServicesAsync(activeOnly: false)).Select(Map).ToList();

    public async Task<CatalogEntry?> FindAsync(CatalogKind kind, int id) =>
        kind == CatalogKind.Material
            ? await repository.FindMaterialAsync(id) is { } material ? Map(material) : null
            : await repository.FindServiceAsync(id) is { } service ? Map(service) : null;

    public async Task<WorkflowResult> SaveAsync(CatalogKind kind, int? id, string name, string? description, bool isActive)
    {
        name = name.Trim();
        description = description?.Trim() ?? string.Empty;
        if (kind == CatalogKind.Material)
        {
            if (name.Length is 0 or > 80 || description.Length > 1000)
            {
                return WorkflowResult.Invalid("Материалът изисква име до 80 и описание до 1000 знака.");
            }

            var material = id.HasValue ? await repository.FindMaterialAsync(id.Value) : new Material();
            if (material is null)
            {
                return WorkflowResult.Missing();
            }

            if (await repository.MaterialNameExistsAsync(name, id))
            {
                return WorkflowResult.Invalid("Вече има материал с това име.");
            }

            material.Name = name;
            material.Description = description;
            material.IsActive = isActive;
            if (!id.HasValue)
            {
                repository.Add(material);
            }

            await repository.SaveAsync();
            return WorkflowResult.Success(material.Id);
        }

        if (name.Length is 0 or > 100 || description.Length is 0 or > 2000)
        {
            return WorkflowResult.Invalid("Услугата изисква име до 100 и описание до 2000 знака.");
        }

        var service = id.HasValue ? await repository.FindServiceAsync(id.Value) : new PrintService();
        if (service is null)
        {
            return WorkflowResult.Missing();
        }

        if (await repository.ServiceNameExistsAsync(name, id))
        {
            return WorkflowResult.Invalid("Вече има услуга с това име.");
        }

        service.Name = name;
        service.Description = description;
        service.IsActive = isActive;
        if (!id.HasValue)
        {
            repository.Add(service);
        }

        await repository.SaveAsync();
        return WorkflowResult.Success(service.Id);
    }

    private static CatalogEntry Map(Material material) =>
        new(material.Id, material.Name, material.Description, material.IsActive);

    private static CatalogEntry Map(PrintService service) =>
        new(service.Id, service.Name, service.Description, service.IsActive);
}
