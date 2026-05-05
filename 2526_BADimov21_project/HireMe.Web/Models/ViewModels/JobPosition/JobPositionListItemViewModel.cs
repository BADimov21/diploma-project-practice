namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single job position item in list views.
/// </summary>
public class JobPositionListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public bool IsOpen { get; set; }
    public int RequiredSkillsCount { get; set; }
    public List<string> SkillNames { get; set; } = new();
}
