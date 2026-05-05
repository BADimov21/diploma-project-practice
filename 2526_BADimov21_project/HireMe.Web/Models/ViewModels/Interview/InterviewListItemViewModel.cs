namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single interview in the list
/// </summary>
public class InterviewListItemViewModel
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
    public bool IsCompleted { get; set; }
    public bool IsUpcoming { get; set; }
    public bool IsPast { get; set; }
    public string StatusBadgeClass { get; set; } = null!;
    public string StatusText { get; set; } = null!;
    
    // Additional application info
    public string JobPositionTitle { get; set; } = null!;
}
