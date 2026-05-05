using Microsoft.AspNetCore.Mvc;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for handling HTTP error responses.
/// Provides custom error pages for 404 Not Found, 401 Unauthorized, 403 Forbidden, and other errors.
/// </summary>
public class ErrorController : Controller
{
    [Route("Error/404")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public new IActionResult NotFound()
    {
        Response.StatusCode = 404;
        return View();
    }

    [Route("Error/401")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public new IActionResult Unauthorized()
    {
        Response.StatusCode = 401;
        return View();
    }

    [Route("Error/403")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Forbidden()
    {
        Response.StatusCode = 403;
        return View();
    }

    [Route("Error/{statusCode}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index(int statusCode)
    {
        Response.StatusCode = statusCode;
        
        return statusCode switch
        {
            401 => View("Unauthorized"),
            403 => View("Forbidden"),
            404 => View("NotFound"),
            _ => View("Generic", statusCode)
        };
    }
}
