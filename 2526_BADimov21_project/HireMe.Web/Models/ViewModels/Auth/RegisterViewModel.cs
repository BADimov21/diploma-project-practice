using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for user registration with profile and role selection.
/// </summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "Имената са задължителни")]
    [StringLength(200, ErrorMessage = "Имената не могат да надвишават 200 знака")]
    [Display(Name = "Имена")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имейлът е задължителен")]
    [HireMe.DomainModel.Validators.EmailAddress(ErrorMessage = "Невалиден имейл адрес")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефонен номер")]
    [StringLength(30, ErrorMessage = "Телефонният номер не може да надвишава 30 знака")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Паролата е задължителна")]
    [StringLength(100, ErrorMessage = "Паролата трябва да е поне {2} знака.", MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Потвърждението на паролата е задължително")]
    [DataType(DataType.Password)]
    [Display(Name = "Потвърди паролата")]
    [Compare(nameof(Password), ErrorMessage = "Паролата и потвърждението не съвпадат.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Моля, изберете роля")]
    [Display(Name = "Роля")]
    public RegistrationRole? Role { get; set; }
}
