namespace HireMe.DomainModel.DTOs.ResponseDTOs.CandidateEducation;

/// <summary>
/// Response DTO for candidate's education entry with institution, degree, and dates
/// </summary>
public class CandidateEducationResponse
{
    public int Id { get; set; }
    public int CandidateId { get; set; }
    public string Institution { get; set; } = null!;
    public string Degree { get; set; } = null!;
    public string? FieldOfStudy { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrentlyEnrolled { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
