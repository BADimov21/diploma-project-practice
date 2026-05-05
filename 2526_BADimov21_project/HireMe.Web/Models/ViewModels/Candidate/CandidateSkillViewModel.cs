namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for candidate skills
/// </summary>
public class CandidateSkillViewModel
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = null!;
    public DateTime? StartedSkillAt { get; set; }
    public int? YearsOfExperience { get; set; }
}
