using HireMe.Persistence.Data.Entities;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for user management and administration.
/// Provides functionality for viewing, updating, and managing user accounts (Admin only).
/// </summary>
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserManager<ApplicationUser> userManager, ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    // GET: /Users
    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, string? roleFilter, int page = 1, int pageSize = 10)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var usersQuery = _userManager.Users
            .Include(u => u.Candidate)
            .AsQueryable();

        // Filter by search term
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            usersQuery = usersQuery.Where(u =>
                u.FullName.Contains(searchTerm) ||
                (u.Email != null && u.Email.Contains(searchTerm))
            );
        }

        if (!string.IsNullOrWhiteSpace(roleFilter))
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(roleFilter);
            var roleUserIds = usersInRole.Select(u => u.Id).ToList();
            usersQuery = usersQuery.Where(u => roleUserIds.Contains(u.Id));
        }

        var totalCount = await usersQuery.CountAsync();

        var users = await usersQuery
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var userViewModels = new List<UserListItemViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var primaryRole = roles.FirstOrDefault() ?? "User";

            userViewModels.Add(new UserListItemViewModel
            {
                Id = user.Id,
                CandidateId = user.Candidate?.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                Role = primaryRole,
                IsActive = user.LockoutEnd is null || user.LockoutEnd <= DateTimeOffset.Now,
                CreatedAt = user.CreatedAt
            });
        }

        var viewModel = new UsersIndexViewModel
        {
            Users = userViewModels,
            SearchTerm = searchTerm,
            RoleFilter = roleFilter,
            TotalCount = totalCount,
            Pagination = new PaginationViewModel
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalCount
            }
        };

        return View(viewModel);
    }

    // POST: /Users/ToggleBan/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleBan(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            TempData["ErrorMessage"] = "Потребителят не е намерен.";
            return RedirectToAction(nameof(Index));
        }

        // Prevent admin from banning themselves
        var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (currentUserId == id.ToString())
        {
            TempData["ErrorMessage"] = "Не може да забраните себе си.";
            return RedirectToAction(nameof(Index));
        }

        // Prevent banning other admins
        var userRoles = await _userManager.GetRolesAsync(user);
        if (userRoles.Contains("Admin"))
        {
            TempData["ErrorMessage"] = "Не може да забраните друг администратор.";
            return RedirectToAction(nameof(Index));
        }

        // Toggle ban status
        if (user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.Now)
        {
            // Unban
            user.LockoutEnd = null;
            await _userManager.UpdateAsync(user);
            TempData["SuccessMessage"] = $"Ограничението за потребителя {user.FullName} е премахнато.";
        }
        else
        {
            // Ban (lockout until year 2099)
            user.LockoutEnd = DateTimeOffset.Now.AddYears(75);
            await _userManager.UpdateAsync(user);
            TempData["SuccessMessage"] = $"Потребителят {user.FullName} е ограничен.";
        }

        return RedirectToAction(nameof(Index));
    }
}
