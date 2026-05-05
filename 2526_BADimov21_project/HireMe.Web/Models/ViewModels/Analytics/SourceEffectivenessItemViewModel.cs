using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for source effectiveness summary.
/// </summary>
public class SourceEffectivenessItemViewModel
{
    public string Source { get; set; } = null!;
    public int TotalApplications { get; set; }
    public int HiredCount { get; set; }
    public double HireRate { get; set; }
    public double AverageReviewScore { get; set; }
}