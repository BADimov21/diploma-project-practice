using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for creating a new interview
/// </summary>
public class CreateInterviewViewModel
{
    [Required(ErrorMessage = "Кандидатурата е задължителна")]
    [Display(Name = "Кандидатура")]
    public int ApplicationId { get; set; }
    
    // InterviewerId set automatically to current user, not submitted from form
    public int? InterviewerId { get; set; }
    
    [Required(ErrorMessage = "Дата и час са задължителни")]
    [Display(Name = "Дата и час")]
    [DataType(DataType.DateTime)]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddDays(1);
    
    [Display(Name = "Бележки")]
    [StringLength(1000, ErrorMessage = "Бележките не могат да надвишават 1000 знака")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }
    
    // For display purposes
    public string? CandidateName { get; set; }
    public string? JobPositionTitle { get; set; }
    
    // Available options for dropdowns
    public List<(int Id, string Name)> AvailableInterviewers { get; set; } = new();
    public List<(int Id, string Display)> AvailableApplications { get; set; } = new();
}
