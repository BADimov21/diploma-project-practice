namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for Skills index page
/// </summary>
public class SkillsIndexViewModel
{
    public List<SkillListItemViewModel> Skills { get; set; } = new();
    public SkillFilterViewModel Filter { get; set; } = new();
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
}
