using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for filtering candidates with support for skills, education, and work experience
/// </summary>
public class CandidateFilterViewModel
{
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [Display(Name = "Minimum Years of Experience (Skills)")]
    public int? MinYearsOfExperience { get; set; }

    [Display(Name = "Maximum Years of Experience (Skills)")]
    public int? MaxYearsOfExperience { get; set; }

    [Display(Name = "Education")]
    public string? Education { get; set; }

    [Display(Name = "Education Degree")]
    public EducationDegree? EducationDegree { get; set; }

    [Display(Name = "Skills")]
    public List<int>? SkillIds { get; set; }

    [Display(Name = "Created After")]
    [DataType(DataType.Date)]
    public DateTime? CreatedAfter { get; set; }

    [Display(Name = "Created Before")]
    [DataType(DataType.Date)]
    public DateTime? CreatedBefore { get; set; }

    [Display(Name = "Minimum Work Experience (Years)")]
    public int? MinWorkExperienceYears { get; set; }

    [Display(Name = "Maximum Work Experience (Years)")]
    public int? MaxWorkExperienceYears { get; set; }

    [Display(Name = "Has Specialty Experience")]
    public bool? HasSpecialtyExperience { get; set; }

    [Display(Name = "Search")]
    public string? SearchTerm { get; set; }

    [Display(Name = "Sort By")]
    public string? SortBy { get; set; }

    [Display(Name = "Page Size")]
    public int PageSize { get; set; } = 10;

    public int CurrentPage { get; set; } = 1;
}
