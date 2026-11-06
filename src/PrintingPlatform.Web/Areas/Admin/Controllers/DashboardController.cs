using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintingPlatform.Web.Common;

namespace PrintingPlatform.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleNames.Administrator)]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
