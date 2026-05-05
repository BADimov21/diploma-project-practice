using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Validators;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Auth;

/// <summary>
/// Request DTO for user login with email and password
/// </summary>
public class LoginRequest
{
    [Required]
    [HireMe.DomainModel.Validators.EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = null!;

    public bool RememberMe { get; set; }
}
