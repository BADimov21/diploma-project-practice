using HireMe.Persistence.Data.Entities;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for accessing current authenticated user information and permissions
/// </summary>
public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    string? FullName { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
    Task<ApplicationUser?> GetUserAsync();
}
