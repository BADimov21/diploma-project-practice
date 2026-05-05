using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for displaying detailed candidate information
/// </summary>
public class CandidateDetailsViewModel
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }

    public bool HasCV { get; set; }
    
    [Display(Name = "About Me")]
    public string? Notes { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public List<CandidateSkillViewModel> Skills { get; set; } = new();
    public List<CandidateEducationViewModel> Educations { get; set; } = new();
    public int ApplicationCount { get; set; }
    public int InterviewCount { get; set; }
}
