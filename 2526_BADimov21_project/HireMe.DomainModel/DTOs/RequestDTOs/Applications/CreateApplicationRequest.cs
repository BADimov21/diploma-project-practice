using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Applications;

/// <summary>
/// Request DTO for creating a new job application
/// </summary>
public class CreateApplicationRequest
{
    [Required]
    public int CandidateId { get; set; }

    [Required]
    public int JobPositionId { get; set; }

    [Required]
    [StringLength(50)]
    public string Source { get; set; } = null!;

    [StringLength(30)]
    public string? EducationLevel { get; set; }

    [Range(0, 50)]
    public int RelevantExperienceYears { get; set; }
}
