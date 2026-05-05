using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for recent activity feed
/// </summary>
public class RecentActivityItemViewModel
{
    public string Type { get; set; } = null!; // Application, Interview, Review, Hire
    public string Description { get; set; } = null!;
    public DateTime Timestamp { get; set; }
    public string IconClass { get; set; } = "bi-circle-fill";
    public string BadgeClass { get; set; } = "bg-secondary";
}