using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Validators;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Auth;

/// <summary>
/// Request DTO for user registration with full name, email, password, and role
/// </summary>
public class RegisterRequest
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [HireMe.DomainModel.Validators.EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = null!;

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = null!;

    [Required]
    [Compare("Password")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = null!;

    [Required]
    public RegistrationRole Role { get; set; } = RegistrationRole.Candidate;
}
