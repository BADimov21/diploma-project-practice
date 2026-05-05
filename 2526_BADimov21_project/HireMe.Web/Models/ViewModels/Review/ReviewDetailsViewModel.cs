namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for review details page
/// </summary>
public class ReviewDetailsViewModel
{
    public int Id { get; set; }
    
    // Review Information
    public int Score { get; set; }
    public string ScoreBadgeClass { get; set; } = null!;
    public string ScoreDescription { get; set; } = null!;
    public string? Comment { get; set; }
    public DateTime ReviewedAt { get; set; }
    
    // Reviewer Information
    public int ReviewerId { get; set; }
    public string ReviewerName { get; set; } = null!;
    public string ReviewerEmail { get; set; } = null!;
    
    // Application Information
    public int ApplicationId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string CandidateEmail { get; set; } = null!;
    public int CandidateId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public int JobPositionId { get; set; }
    public string ApplicationStatus { get; set; } = null!;
    public DateTime AppliedAt { get; set; }
    
    // Permissions
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
}
