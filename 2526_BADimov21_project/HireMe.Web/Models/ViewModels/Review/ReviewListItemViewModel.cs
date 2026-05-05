namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single review in the list
/// </summary>
public class ReviewListItemViewModel
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string JobPositionTitle { get; set; } = null!;
    public int ReviewerId { get; set; }
    public string ReviewerName { get; set; } = null!;
    public int Score { get; set; }
    public string ScoreBadgeClass { get; set; } = null!;
    public string? Comment { get; set; }
    public DateTime ReviewedAt { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
}
