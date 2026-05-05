namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for displaying candidate in list views
/// </summary>
public class CandidateIndexViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int SkillCount { get; set; }
    public int EducationCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasCV { get; set; }
}
