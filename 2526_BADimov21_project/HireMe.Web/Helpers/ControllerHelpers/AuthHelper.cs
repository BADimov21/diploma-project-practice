using Microsoft.AspNetCore.Mvc;

namespace HireMe.Web.Controllers;

public partial class AuthController
{
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        // Only redirect to local URLs to avoid open-redirect issues.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
