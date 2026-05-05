using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for application funnel visualization
/// </summary>
public class FunnelStageViewModel
{
    public string Status { get; set; } = null!;
    public int SortOrder { get; set; }
    public int Count { get; set; }
    public double Percentage { get; set; }
    public double DropOffRate { get; set; }
    public string BadgeClass { get; set; } = "bg-secondary";
}