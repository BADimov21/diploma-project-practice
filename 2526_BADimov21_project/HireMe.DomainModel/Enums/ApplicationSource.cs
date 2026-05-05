using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.Enums;

/// <summary>
/// Represents the source from which a candidate learned about the company.
/// </summary>
public enum ApplicationSource
{
    [Display(Name = "Уеб приложение")]
    WebApplication,

    [Display(Name = "Сайт на компанията")]
    CompanyWebsite,

    [Display(Name = "LinkedIn")]
    LinkedIn,

    [Display(Name = "Jobs.bg")]
    JobsBg,

    [Display(Name = "Препоръка")]
    Referral,

    [Display(Name = "Социални мрежи")]
    SocialMedia,

    [Display(Name = "Кариерен форум")]
    CareerFair,

    [Display(Name = "Друго")]
    Other
}