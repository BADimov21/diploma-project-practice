using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Candidates;

/// <summary>
/// Request DTO for adding a skill to a candidate's profile with optional start date
/// </summary>
public class AddCandidateSkillRequest
{
    [Required]
    public int SkillId { get; set; }

    public DateTime? StartedSkillAt { get; set; }
}
