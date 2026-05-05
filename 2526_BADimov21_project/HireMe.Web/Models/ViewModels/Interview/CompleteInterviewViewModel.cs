using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for completing an interview
/// </summary>
public class CompleteInterviewViewModel
{
    public int InterviewId { get; set; }
    
    [Required(ErrorMessage = "Бележките за приключване са задължителни")]
    [Display(Name = "Бележки от интервюто")]
    [StringLength(2000, ErrorMessage = "Бележките не могат да надвишават 2000 знака")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }
    
    [Display(Name = "Completed At")]
    [DataType(DataType.DateTime)]
    public DateTime CompletedAt { get; set; } = DateTime.Now;
    
    // For display purposes
    public string CandidateName { get; set; } = null!;
    public string JobPositionTitle { get; set; } = null!;
    public DateTime ScheduledAt { get; set; }
}
