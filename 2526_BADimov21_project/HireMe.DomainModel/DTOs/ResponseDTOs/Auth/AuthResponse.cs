namespace HireMe.DomainModel.DTOs.ResponseDTOs.Auth;

/// <summary>
/// Response DTO for authentication operations (login, register, logout)
/// Contains success status, message, errors, and user information
/// </summary>
public class AuthResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<string>? Errors { get; set; }
    public UserInfoResponse? User { get; set; }
}

/// <summary>
/// Response DTO containing authenticated user's basic information and roles
/// </summary>
public class UserInfoResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
