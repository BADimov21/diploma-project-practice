using HireMe.DomainModel.DTOs.ResponseDTOs.Skills;
using HireMe.DomainModel.DTOs.ResponseDTOs.CandidateEducation;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

/// <summary>
/// Response DTO for candidate with full profile including CV, skills, and education
/// </summary>
public class CandidateResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public bool HasCV { get; set; }
    public string? CVFileName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<CandidateSkillResponse>? Skills { get; set; }
    public List<CandidateEducationResponse>? Educations { get; set; }
}

/// <summary>
/// Response DTO for a skill associated with a candidate, including optional start date
/// </summary>
public class CandidateSkillResponse
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = null!;
    public DateTime? StartedSkillAt { get; set; }
    public int? YearsOfExperience { get; set; } // Calculated from StartedSkillAt
}
