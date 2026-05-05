using HireMe.DomainModel.Base;
using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for recruitment analytics and reporting.
/// Used to generate analytical data for specific time periods and criteria.
/// Supports filtering by date ranges with automatic min/max value handling.
/// </summary>
public class AnalyticsFilter : IFilter
{
    /// <summary>
    /// Start date for analytics period (no minimum, can go back indefinitely)
    /// If EndDate is also set, StartDate must be less than or equal to EndDate
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// End date for analytics period (no maximum beyond current date)
    /// If StartDate is also set, EndDate must be greater than or equal to StartDate
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Filter by specific job position IDs
    /// </summary>
    public List<int>? JobPositionIds { get; set; }

    /// <summary>
    /// Filter by specific application sources (e.g., "LinkedIn", "Indeed", "Уеб приложение")
    /// </summary>
    public List<string>? Sources { get; set; }

    /// <summary>
    /// Filter by specific application statuses
    /// </summary>
    public List<ApplicationStatus>? Statuses { get; set; }

    /// <summary>
    /// Include only hired candidates in analytics
    /// </summary>
    public bool? OnlyHired { get; set; }

    /// <summary>
    /// Include only rejected candidates in analytics
    /// </summary>
    public bool? OnlyRejected { get; set; }

    /// <summary>
    /// Filter by user who created the job positions
    /// </summary>
    public int? CreatedBy { get; set; }

    /// <summary>
    /// Validates that the date range is valid (StartDate <= EndDate if both are set)
    /// </summary>
    /// <returns>True if date range is valid, false if invalid</returns>
    public bool IsDateRangeValid()
    {
        if (StartDate.HasValue && EndDate.HasValue)
        {
            return StartDate.Value <= EndDate.Value;
        }
        return true;
    }
}
