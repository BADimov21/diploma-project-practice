using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for displaying detailed job position information with required skills and application status.
/// </summary>
public class JobPositionDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public bool IsOpen { get; set; }
    public List<JobPositionSkillViewModel> RequiredSkills { get; set; } = new();
    public int ApplicationCount { get; set; }
    public bool HasApplied { get; set; }
    public List<CandidateRankingResponse> RankedCandidates { get; set; } = new();
    public bool RankingLoadFailed { get; set; }
    
    // Pagination for ranked candidates
    public int RankingPage { get; set; } = 1;
    public int RankingPageSize { get; set; } = 10;
    public int RankingTotalCount { get; set; } = 0;
}
