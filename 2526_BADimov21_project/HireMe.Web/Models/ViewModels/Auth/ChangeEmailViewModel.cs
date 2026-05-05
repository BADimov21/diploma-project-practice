using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for changing user email address with current and new email validation
/// </summary>
public class ChangeEmailViewModel
{
    [Required(ErrorMessage = "Текущият имейл е задължителен")]
    [HireMe.DomainModel.Validators.EmailAddress]
    [Display(Name = "Текущ имейл")]
    public string CurrentEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Новият имейл е задължителен")]
    [HireMe.DomainModel.Validators.EmailAddress]
    [Display(Name = "Нов имейл")]
    public string NewEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Паролата е задължителна")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;
}
