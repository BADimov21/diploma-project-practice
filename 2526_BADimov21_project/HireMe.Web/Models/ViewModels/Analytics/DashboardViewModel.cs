using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for main dashboard
/// </summary>
public class DashboardViewModel
{
    // Overview Stats
    public int TotalJobPositions { get; set; }
    public int OpenJobPositions { get; set; }
    public int ClosedJobPositions { get; set; }
    public int TotalApplications { get; set; }
    public int NewApplicationsToday { get; set; }
    public int TotalCandidates { get; set; }
    public int InterviewsScheduled { get; set; }
    public int OffersExtended { get; set; }
    public int CandidatesHired { get; set; }
    public double AverageTimeToHire { get; set; }
    public double OverallConversionRate { get; set; }

    // Funnel Data
    public List<FunnelStageViewModel> ApplicationFunnel { get; set; } = new();

    // Recent Activity
    public List<RecentActivityItemViewModel> RecentActivities { get; set; } = new();

    // Source effectiveness
    public List<SourceEffectivenessItemViewModel> SourceEffectiveness { get; set; } = new();

    // Filter
    public AnalyticsFilterViewModel Filter { get; set; } = new();

    // Current User Info
    public string CurrentUserRole { get; set; } = "HR";
}
