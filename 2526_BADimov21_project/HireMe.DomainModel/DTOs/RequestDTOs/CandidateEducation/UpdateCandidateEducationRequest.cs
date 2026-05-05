using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;

/// <summary>
/// Request DTO for updating candidate's education entry
/// </summary>
public class UpdateCandidateEducationRequest
{
    [Required]
    public int Id { get; set; }

    [StringLength(100)]
    public string? Institution { get; set; }

    [StringLength(100, MinimumLength = 2)]
    public string? Degree { get; set; }

    [StringLength(100)]
    public string? FieldOfStudy { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public bool? IsCurrentlyEnrolled { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}
