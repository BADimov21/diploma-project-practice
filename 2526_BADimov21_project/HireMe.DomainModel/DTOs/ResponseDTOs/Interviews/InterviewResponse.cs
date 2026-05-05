namespace HireMe.DomainModel.DTOs.ResponseDTOs.Interviews;

/// <summary>
/// Response DTO for interview with candidate, interviewer, and completion info
/// </summary>
public class InterviewResponse
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = null!;
    public int InterviewerId { get; set; }
    public string InterviewerName { get; set; } = null!;
    public DateTime ScheduledAt { get; set; }
    public string? Notes { get; set; }
    public DateTime? CompletedAt { get; set; }
}
