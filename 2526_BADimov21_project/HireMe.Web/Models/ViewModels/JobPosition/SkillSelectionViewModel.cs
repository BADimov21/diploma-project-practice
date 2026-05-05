namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for skill selection in dropdown lists with selected state.
/// </summary>
public class SkillSelectionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public bool IsSelected { get; set; }
}
