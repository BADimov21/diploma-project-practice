using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Validators;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for changing user password with current and new password validation
/// </summary>
public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Текущата парола е задължителна")]
    [DataType(DataType.Password)]
    [Display(Name = "Текуща парола")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Новата парола е задължителна")]
    [StringLength(100, ErrorMessage = "{0} трябва да е поне {2} знака.", MinimumLength = 8)]
    [StrongPassword]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    [Compare("NewPassword", ErrorMessage = "Новата парола и потвърждението не съвпадат.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
