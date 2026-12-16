using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

// صفحات الأخطاء: مفتوحة للكل (حتى اللي مش مسجّل دخول)
// بدون [HttpGet] عشان تشتغل حتى لو الخطأ صار بطلب POST
[AllowAnonymous]
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    // /Error   ← أي Exception ما انمسك (UseExceptionHandler)
    [Route("Error")]
    public IActionResult Index()
    {
        var error = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (error is not null)
            _logger.LogError(error.Error, "Unhandled exception on {Path}", error.Path);

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("ServerError");
    }

    // /Error/404 ...   ← أي رد بدون محتوى (UseStatusCodePagesWithReExecute)، مثل return NotFound()
    [Route("Error/{statusCode:int}")]
    public IActionResult Status(int statusCode)
    {
        Response.StatusCode = statusCode;

        return statusCode == StatusCodes.Status404NotFound
            ? View("NotFound")
            : View("ServerError");
    }
}
