using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for interview filtering
/// </summary>
public class InterviewFilterViewModel
{
    [Display(Name = "Search")]
    public string? SearchTerm { get; set; }

    [Display(Name = "Application ID")]
    public int? ApplicationId { get; set; }
    
    [Display(Name = "Scheduled After")]
    [DataType(DataType.Date)]
    public DateTime? ScheduledAfter { get; set; }
    
    [Display(Name = "Scheduled Before")]
    [DataType(DataType.Date)]
    public DateTime? ScheduledBefore { get; set; }
    
    [Display(Name = "Status")]
    public string? Status { get; set; } // "Upcoming", "Past", "Completed", "All"
}
