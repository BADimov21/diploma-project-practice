using HireMe.DomainModel.DTOs.RequestDTOs.Auth;
using HireMe.DomainModel.DTOs.ResponseDTOs.Auth;
using HireMe.DomainModel.Enums;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for user authentication, registration, login, logout, and password management.
/// Uses ASP.NET Core Identity for secure authentication.
/// </summary>
public partial class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly HireMeDbContext _db;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        RoleManager<ApplicationRole> roleManager,
        HireMeDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _db = db;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        // Check if user already exists
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Потребител с този имейл вече съществува",
                Errors = new List<string> { "Имейлът вече е регистриран" }
            };
        }

        // Ensure role exists
        var roleName = request.Role.ToString();

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new ApplicationRole { Name = roleName });
        }

        // Create ApplicationUser
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            PhoneNumber = request.PhoneNumber,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Неуспешно създаване на потребител",
                Errors = result.Errors.Select(TranslateIdentityError).ToList()
            };
        }

        // Assign role
        await _userManager.AddToRoleAsync(user, roleName);

        // If role is Candidate, create Candidate profile automatically
        if (request.Role == RegistrationRole.Candidate)
        {
            var candidate = new Candidate
            {
                UserId = user.Id,
                CreatedAt = DateTime.Now
            };
            _db.Candidates.Add(candidate);
            await _db.SaveChangesAsync();
        }

        // Auto-login after registration
        await _signInManager.SignInAsync(user, isPersistent: false);

        // Get user info
        var userInfo = await GetUserInfoAsync(user);

        return new AuthResponse
        {
            Success = true,
            Message = "Registration successful",
            User = userInfo
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Невалиден имейл или парола",
                Errors = new List<string> { "Неуспешен вход" }
            };
        }

        if (!user.IsActive)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Вашият акаунт е деактивиран",
                Errors = new List<string> { "Акаунтът е неактивен" }
            };
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            var errors = new List<string>();
            if (result.IsLockedOut) 
            {
                errors.Add("Акаунтът е заключен поради множество неуспешни опити за вход");
            }
            else if (result.IsNotAllowed) 
            {
                errors.Add("Входът не е разрешен");
            }
            else 
            {
                errors.Add("Невалиден имейл или парола");
            }

            return new AuthResponse
            {
                Success = false,
                Message = "Неуспешен вход",
                Errors = errors
            };
        }

        // Get user info
        var userInfo = await GetUserInfoAsync(user);

        return new AuthResponse
        {
            Success = true,
            Message = "Login successful",
            User = userInfo
        };
    }

    public async Task<AuthResponse> LogoutAsync()
    {
        await _signInManager.SignOutAsync();

        return new AuthResponse
        {
            Success = true,
            Message = "Logged out successfully"
        };
    }

    public async Task<AuthResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Потребителят не е намерен",
                Errors = new List<string> { "Потребителят не съществува" }
            };
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
        {
            return new AuthResponse
            {
                Success = false,
                Message = "Неуспешна смяна на паролата",
                Errors = result.Errors.Select(TranslateIdentityError).ToList()
            };
        }

        return new AuthResponse
        {
            Success = true,
            Message = "Password changed successfully"
        };
    }

    public async Task<UserInfoResponse?> GetCurrentUserAsync()
    {
        var user = await _userManager.GetUserAsync(_signInManager.Context.User);
        if (user is null)
        {
            return null;
        }

        return await GetUserInfoAsync(user);
    }

    public async Task<UserInfoResponse?> GetUserByIdAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        return await GetUserInfoAsync(user);
    }

}
