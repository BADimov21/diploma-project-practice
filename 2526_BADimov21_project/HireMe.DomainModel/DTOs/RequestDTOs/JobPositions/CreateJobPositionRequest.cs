using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;

/// <summary>
/// Request DTO for creating a new job position with title, description, and required skills
/// </summary>
public class CreateJobPositionRequest
{
    [Required]
    [StringLength(100)]
    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public List<JobPositionSkillRequest>? RequiredSkills { get; set; }
}

/// <summary>
/// Request DTO for specifying a required skill for a job position with requirement flag and weight
/// </summary>
public class JobPositionSkillRequest
{
    [Required]
    public int SkillId { get; set; }

    public bool IsRequired { get; set; } = true;

    [Range(0, 1)]
    public decimal? Weight { get; set; } = 0.5m;
}
