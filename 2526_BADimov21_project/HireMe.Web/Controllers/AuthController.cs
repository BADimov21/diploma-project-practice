using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using HireMe.DomainModel.Enums;
using HireMe.Web.Models.ViewModels;
using HireMe.Persistence.Data.Entities;
using HireMe.Infrastructure.Contracts;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for user authentication and account management.
/// Handles login, registration, password/email changes, and access control.
/// </summary>
public partial class AuthController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AuthController> _logger;
    private readonly ICandidateService _candidateService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AuthController> logger,
        ICandidateService candidateService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
        _candidateService = candidateService;
    }

    // GET: /Auth/Login
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST: /Auth/Login
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Check if user is banned (permanently locked out)
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is not null && user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow.AddYears(10))
        {
            _logger.LogWarning("Banned user attempted to login: {Email}", model.Email);
            ModelState.AddModelError(string.Empty, "Акаунтът, свързан с този имейл, е ограничен.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, 
            model.Password, 
            model.RememberMe, 
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("User logged in.");
            return RedirectToLocal(model.ReturnUrl);
        }
        
        if (result.IsLockedOut)
        {
            _logger.LogWarning("User account locked out.");
            ModelState.AddModelError(string.Empty, "Акаунтът е заключен поради многократни неуспешни опити за вход. Опитайте отново след 5 минути.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Невалиден имейл или парола. Проверете данните си и опитайте отново.");
        return View(model);
    }

    // GET: /Auth/Register
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    // POST: /Auth/Register
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Check if phone number already exists (if provided)
        if (!string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            var existingUserWithPhone = await _userManager.Users
                .FirstOrDefaultAsync(u => u.PhoneNumber == model.PhoneNumber);
            
            if (existingUserWithPhone is not null)
            {
                ModelState.AddModelError(string.Empty, 
                    $"A user with the phone number '{model.PhoneNumber}' already exists. Please use a different phone number.");
                return View(model);
            }
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            _logger.LogInformation("User created a new account with password.");
            
            // Assign role to user
            if (model.Role.HasValue)
            {
                var roleName = model.Role.Value.ToString();
                await _userManager.AddToRoleAsync(user, roleName);
                _logger.LogInformation("User assigned to role: {Role}", roleName);
            }

            // If registering as Candidate, auto-create Candidate profile
            if (model.Role == RegistrationRole.Candidate)
            {
                _candidateService.Add(new CreateCandidateRequest { UserId = user.Id });
                _logger.LogInformation("Candidate profile created for user {UserId}.", user.Id);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // Filter and consolidate error messages
        var errorMessages = new HashSet<string>();
        var hasDuplicateEmail = false;
        
        foreach (var error in result.Errors)
        {
            // Check if it's a duplicate email/username error
            if (error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail")
            {
                if (!hasDuplicateEmail)
                {
                    errorMessages.Add($"An account with the email '{model.Email}' already exists. Please use a different email or try logging in.");
                    hasDuplicateEmail = true;
                }
            }
            else
            {
                errorMessages.Add(error.Description);
            }
        }

        foreach (var message in errorMessages)
        {
            ModelState.AddModelError(string.Empty, message);
        }

        return View(model);
    }

    // POST: /Auth/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User logged out.");
        return RedirectToAction("Index", "Home");
    }

    // GET: /Auth/ChangePassword
    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View();
    }

    // POST: /Auth/ChangePassword
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Login");
        }

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user);
            _logger.LogInformation("User changed their password successfully.");
            TempData["SuccessMessage"] = "Паролата е сменена успешно.";
            return RedirectToAction("Index", "Home");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    // GET: /Auth/ChangeEmail
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> ChangeEmail()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Login");
        }

        var model = new ChangeEmailViewModel
        {
            CurrentEmail = user.Email ?? string.Empty
        };
        return View(model);
    }

    // POST: /Auth/ChangeEmail
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeEmail(ChangeEmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Login");
        }

        // Verify password
        var passwordCheck = await _userManager.CheckPasswordAsync(user, model.Password);
        if (!passwordCheck)
        {
            ModelState.AddModelError(string.Empty, "Грешна парола.");
            return View(model);
        }

        // Check if email is already taken
        var existingUser = await _userManager.FindByEmailAsync(model.NewEmail);
        if (existingUser is not null && existingUser.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.NewEmail), "Имейлът вече се използва.");
            return View(model);
        }

        // Update email
        var setEmailResult = await _userManager.SetEmailAsync(user, model.NewEmail);
        if (!setEmailResult.Succeeded)
        {
            foreach (var error in setEmailResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Update username to match email
        var setUsernameResult = await _userManager.SetUserNameAsync(user, model.NewEmail);
        if (!setUsernameResult.Succeeded)
        {
            foreach (var error in setUsernameResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        _logger.LogInformation("User changed their email successfully.");
        TempData["SuccessMessage"] = "Имейлът е сменен успешно.";
        return RedirectToAction("Index", "Home");
    }

    // GET: /Auth/AccessDenied
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return RedirectToAction("Forbidden", "Error");
    }
}
