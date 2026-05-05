namespace HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;

/// <summary>
/// Source effectiveness analytics showing quality of candidates from each source
/// </summary>
public class SourceEffectivenessResponse
{
    public string Source { get; set; } = null!;
    public int TotalApplications { get; set; }
    public int InterviewedCount { get; set; }
    public int OfferedCount { get; set; }
    public int HiredCount { get; set; }
    public double InterviewRate { get; set; } // % reaching interview stage
    public double OfferRate { get; set; } // % receiving offers
    public double HireRate { get; set; } // % successfully hired
    public double AverageReviewScore { get; set; }
    public double ConversionRate { get; set; } // % from applied to hired
}
