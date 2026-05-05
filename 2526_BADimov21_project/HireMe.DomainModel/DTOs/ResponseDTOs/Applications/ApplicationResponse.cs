using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Applications;

/// <summary>
/// Response DTO for job application with candidate, position, status, and review information
/// </summary>
public class ApplicationResponse
{
    public int Id { get; set; }
    public int CandidateId { get; set; }
    public int CandidateUserId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string CandidateEmail { get; set; } = null!;
    public int JobPositionId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public ApplicationStatus Status { get; set; }
    public string? Source { get; set; }
    public string? EducationLevel { get; set; }
    public int? RelevantExperienceYears { get; set; }
    public DateTime AppliedAt { get; set; }
    public double? AverageScore { get; set; }
    public int ReviewCount { get; set; }
}
