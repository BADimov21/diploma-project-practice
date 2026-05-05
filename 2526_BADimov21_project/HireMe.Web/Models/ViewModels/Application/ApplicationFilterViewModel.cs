using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for application filtering
/// </summary>
public class ApplicationFilterViewModel
{
    [Display(Name = "Search")]
    public string? SearchTerm { get; set; }

    [Display(Name = "Job Position")]
    public string? JobPositionTitle { get; set; }
    
    [Display(Name = "Status")]
    public ApplicationStatus? Status { get; set; }
    
    [Display(Name = "Source")]
    public string? Source { get; set; }
    
    [Display(Name = "Applied After")]
    [DataType(DataType.Date)]
    public DateTime? AppliedAfter { get; set; }
    
    [Display(Name = "Applied Before")]
    [DataType(DataType.Date)]
    public DateTime? AppliedBefore { get; set; }
    
    [Display(Name = "Minimum Score")]
    [Range(0, 10)]
    public double? MinAverageScore { get; set; }
}