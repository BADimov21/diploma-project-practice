namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Dashboard summary statistics
/// </summary>
public class DashboardStatsResponse
{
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
}
