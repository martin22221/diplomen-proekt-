using Microsoft.AspNetCore.Mvc;

namespace PrintingPlatform.Web.Extensions;

public static class ControllerExtensions
{
    // Връща оформената страница за грешка със запазен HTTP код (напр. 409) и обяснение за потребителя,
    // вместо голия текст, който връщат Conflict("...") и BadRequest("...").
    public static ViewResult ErrorPage(this Controller controller, int statusCode, string? message)
    {
        controller.Response.StatusCode = statusCode;
        controller.ViewData["Message"] = message;
        return controller.View("~/Views/Home/Status.cshtml", statusCode);
    }
}
