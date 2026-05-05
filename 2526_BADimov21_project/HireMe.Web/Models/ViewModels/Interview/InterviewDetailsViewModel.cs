namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for interview details page
/// </summary>
public class InterviewDetailsViewModel
{
    public int Id { get; set; }
    
    // Interview Information
    public DateTime ScheduledAt { get; set; }
    public string? Notes { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsUpcoming { get; set; }
    public bool IsPast { get; set; }
    
    // Candidate Information
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string CandidateEmail { get; set; } = null!;
    public string? CandidatePhone { get; set; }
    public bool HasCandidateCV { get; set; }
    
    // Interviewer Information
    public int InterviewerId { get; set; }
    public string InterviewerName { get; set; } = null!;
    public string InterviewerEmail { get; set; } = null!;
    
    // Application Information
    public int ApplicationId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public string ApplicationStatus { get; set; } = null!;
    
    // Permissions
    public bool CanEdit { get; set; }
    public bool CanComplete { get; set; }
    public bool CanDelete { get; set; }
}
