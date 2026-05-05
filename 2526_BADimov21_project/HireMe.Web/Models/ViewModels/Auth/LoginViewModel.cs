using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for user login form with email, password, and remember me option
/// </summary>
public class LoginViewModel
{
    [Required(ErrorMessage = "Имейлът е задължителен")]
    [HireMe.DomainModel.Validators.EmailAddress(ErrorMessage = "Невалиден имейл адрес")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Паролата е задължителна")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
