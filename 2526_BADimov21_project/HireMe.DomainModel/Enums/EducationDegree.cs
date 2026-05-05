using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.Enums;

/// <summary>
/// Represents the highest education degree of a candidate.
/// </summary>
public enum EducationDegree
{
    [Display(Name = "Средно")]
    Secondary,

    [Display(Name = "Професионален бакалавър")]
    ProfessionalBachelor,

    [Display(Name = "Бакалавър")]
    Bachelor,

    [Display(Name = "Магистър")]
    Master,

    [Display(Name = "Доктор")]
    Doctor
}