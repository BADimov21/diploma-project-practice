namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Recruiter performance analytics
/// </summary>
public class RecruiterPerformanceResponse
{
    public int RecruiterId { get; set; }
    public string RecruiterName { get; set; } = null!;
    public int TotalJobPositions { get; set; }
    public int ClosedPositions { get; set; }
    public int TotalApplications { get; set; }
    public int HiredCandidates { get; set; }
    public double AverageTimeToHire { get; set; }
    public double HireRate { get; set; } // % of applications resulting in hires
    public double PositionFillRate { get; set; } // % of positions successfully filled
}
