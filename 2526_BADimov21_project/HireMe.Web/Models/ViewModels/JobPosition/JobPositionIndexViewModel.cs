namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for the job positions index page with list of positions, filters, and pagination.
/// </summary>
public class JobPositionIndexViewModel
{
    public List<JobPositionListItemViewModel> JobPositions { get; set; } = new();
    public JobPositionFilterViewModel Filters { get; set; } = new();
    public PaginationViewModel Pagination { get; set; } = new();
    public List<SkillSelectionViewModel> AvailableSkills { get; set; } = new();
}
