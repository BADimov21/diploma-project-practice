using HireMe.DomainModel.DTOs.RequestDTOs.Auth;
using HireMe.DomainModel.DTOs.ResponseDTOs.Auth;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for user authentication, registration, and account management
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> LogoutAsync();
    Task<AuthResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request);
    Task<UserInfoResponse?> GetCurrentUserAsync();
    Task<UserInfoResponse?> GetUserByIdAsync(int userId);
}
