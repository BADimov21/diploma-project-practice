using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Conversion rate analytics showing candidate progression through stages
/// </summary>
public class ConversionRateResponse
{
    public ApplicationStatus FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; }
    public int TotalCandidates { get; set; }
    public int ConvertedCandidates { get; set; }
    public double ConversionRate { get; set; } // % moving from one stage to next
    public double AverageDaysInStage { get; set; }
}
