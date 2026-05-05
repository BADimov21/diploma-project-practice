using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for review filtering
/// </summary>
public class ReviewFilterViewModel
{
    [Display(Name = "Search")]
    public string? SearchTerm { get; set; }

    [Display(Name = "Application ID")]
    public int? ApplicationId { get; set; }
    
    [Display(Name = "Minimum Score")]
    [Range(1, 10)]
    public int? MinScore { get; set; }
    
    [Display(Name = "Maximum Score")]
    [Range(1, 10)]
    public int? MaxScore { get; set; }
    
    [Display(Name = "Reviewed After")]
    [DataType(DataType.Date)]
    public DateTime? ReviewedAfter { get; set; }
    
    [Display(Name = "Reviewed Before")]
    [DataType(DataType.Date)]
    public DateTime? ReviewedBefore { get; set; }
    
    [Display(Name = "Has Comments")]
    public bool? HasComment { get; set; }
}
