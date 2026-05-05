namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for deleting a candidate
/// </summary>
public class CandidateDeleteViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public bool HasCV { get; set; }
    public int SkillCount { get; set; }
    public int EducationCount { get; set; }
    public int ApplicationCount { get; set; }
    public int InterviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
