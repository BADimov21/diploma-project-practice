using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Application funnel analytics showing candidate distribution across stages
/// </summary>
public class ApplicationFunnelResponse
{
    public ApplicationStatus Status { get; set; }
    public int Count { get; set; }
    public double Percentage { get; set; } // % of total applications
    public double DropOffRate { get; set; } // % lost from previous stage
}
