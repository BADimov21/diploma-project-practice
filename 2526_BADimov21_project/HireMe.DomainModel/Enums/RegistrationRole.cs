using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.Enums;

/// <summary>
/// Represents the role selected during account registration.
/// </summary>
public enum RegistrationRole
{
    [Display(Name = "Кандидат (Търся работа)")]
    Candidate,

    [Display(Name = "ЧР (Мениджър по наемане)")]
    HR,
    
    [Display(Name = "Асистент (Нова роля)")]
    RecruiterAssistant
}