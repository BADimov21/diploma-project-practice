using HireMe.DomainModel.Base;
using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering candidates.
/// Supports filtering by skills, experience, education level, keywords, and date ranges.
/// </summary>
public class CandidateFilter : IFilter
{
    /// <summary>
    /// Filter by candidate's email
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Filter by candidate's phone number
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Minimum years of experience
    /// </summary>
    public int? MinYearsOfExperience { get; set; }

    /// <summary>
    /// Maximum years of experience
    /// </summary>
    public int? MaxYearsOfExperience { get; set; }

    /// <summary>
    /// Filter by education (partial match) - can be degree, field, or institution
    /// </summary>
    public string? Education { get; set; }

    /// <summary>
    /// Filter by specific education degree level (Доктор, Магистър, Бакалавър, etc.)
    /// </summary>
    public EducationDegree? EducationDegree { get; set; }

    /// <summary>
    /// Filter by skill IDs (candidate must have at least one)
    /// </summary>
    public List<int>? SkillIds { get; set; }

    /// <summary>
    /// Filter candidates created after this date
    /// </summary>
    public DateTime? CreatedAfter { get; set; }

    /// <summary>
    /// Filter candidates created before this date
    /// </summary>
    public DateTime? CreatedBefore { get; set; }

    /// <summary>
    /// Filter by whether candidate has CV uploaded
    /// </summary>
    public bool? HasCV { get; set; }

    /// <summary>
    /// Filter by minimum work experience in years
    /// </summary>
    public int? MinWorkExperienceYears { get; set; }

    /// <summary>
    /// Filter by maximum work experience in years
    /// </summary>
    public int? MaxWorkExperienceYears { get; set; }

    /// <summary>
    /// Filter candidates with specialty-specific experience
    /// </summary>
    public bool? HasSpecialtyExperience { get; set; }
}
