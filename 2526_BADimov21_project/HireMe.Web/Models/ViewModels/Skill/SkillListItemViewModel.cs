namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single skill in the list
/// </summary>
public class SkillListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int? YearsOfExperience { get; set; }
}
