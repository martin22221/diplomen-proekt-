using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using PrintingPlatform.Web.Services;

namespace PrintingPlatform.Web.Controllers;

[Authorize(Policy = AccessPolicies.ModelFile)]
public sealed class ModelFilesController(PrintingRepository repository, ModelFileStorage storage) : Controller
{
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Download(int id)
    {
        string? customerId = null;
        if (!User.IsInRole(RoleNames.Operator))
        {
            customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (customerId is null)
            {
                return Forbid();
            }
        }

        var file = await repository.FindFileAsync(id, customerId);
        var contents = file is null ? null : storage.OpenRead(file.StorageKey);
        if (file is null || contents is null)
        {
            return NotFound();
        }

        return File(contents, "application/octet-stream", file.OriginalName);
    }
}
