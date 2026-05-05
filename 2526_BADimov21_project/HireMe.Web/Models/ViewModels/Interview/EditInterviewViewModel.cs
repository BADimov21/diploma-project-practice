using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for editing an interview
/// </summary>
public class EditInterviewViewModel
{
    public int Id { get; set; }
    
    // InterviewerId cannot be changed after creation
    public int InterviewerId { get; set; }
    public string? InterviewerName { get; set; }
    
    [Required(ErrorMessage = "Дата и час са задължителни")]
    [Display(Name = "Дата и час")]
    [DataType(DataType.DateTime)]
    public DateTime ScheduledAt { get; set; }
    
    [Display(Name = "Бележки")]
    [StringLength(1000, ErrorMessage = "Бележките не могат да надвишават 1000 знака")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }
    
    // For display purposes
    public string? CandidateName { get; set; }
    public string? JobPositionTitle { get; set; }
    public int ApplicationId { get; set; }
}
