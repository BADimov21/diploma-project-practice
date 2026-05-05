namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Time-to-hire analytics showing average days to hire candidates
/// </summary>
public class TimeToHireResponse
{
    public int JobPositionId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public int HiredCandidatesCount { get; set; }
    public double AverageDaysToHire { get; set; }
    public double MedianDaysToHire { get; set; }
    public int MinDaysToHire { get; set; }
    public int MaxDaysToHire { get; set; }
}
