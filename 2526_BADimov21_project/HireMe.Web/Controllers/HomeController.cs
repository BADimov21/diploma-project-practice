using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using HireMe.Persistence.Data.Entities;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for home page and general pages.
/// Handles landing page, privacy policy, and error pages.
/// </summary>
public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is not null)
            {
                ViewBag.UserFullName = user.FullName;
            }
        }
        
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
