using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Auth;

/// <summary>
/// Request DTO for changing user password with current and new password validation
/// </summary>
public class ChangePasswordRequest
{
    [Required]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = null!;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = null!;

    [Required]
    [Compare("NewPassword")]
    [DataType(DataType.Password)]
    public string ConfirmNewPassword { get; set; } = null!;
}
