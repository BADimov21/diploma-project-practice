using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;

/// <summary>
/// Request DTO for creating a new education entry for a candidate
/// </summary>
public class CreateCandidateEducationRequest
{
    [Required]
    public int CandidateId { get; set; }

    [Required]
    [StringLength(100)]
    public string Institution { get; set; } = null!;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Degree { get; set; } = null!;

    [StringLength(100)]
    public string? FieldOfStudy { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public bool IsCurrentlyEnrolled { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}
