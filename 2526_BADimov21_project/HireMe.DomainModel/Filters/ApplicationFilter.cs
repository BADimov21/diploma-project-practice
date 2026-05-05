using HireMe.DomainModel.Base;
using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering job applications.
/// Supports filtering by status, stages, source, and dates.
/// </summary>
public class ApplicationFilter : IFilter
{
    /// <summary>
    /// Filter applications by multiple job position IDs.
    /// </summary>
    public List<int>? JobPositionIds { get; set; }

    /// <summary>
    /// Filter by specific candidate ID
    /// </summary>
    public int? CandidateId { get; set; }

    /// <summary>
    /// Filter by specific job position ID
    /// </summary>
    public int? JobPositionId { get; set; }

    /// <summary>
    /// Filter by job position title (partial match)
    /// </summary>
    public string? JobPositionTitle { get; set; }

    /// <summary>
    /// Filter by application status
    /// </summary>
    public ApplicationStatus? Status { get; set; }

    /// <summary>
    /// Filter by multiple statuses (candidate must match at least one)
    /// </summary>
    public List<ApplicationStatus>? Statuses { get; set; }

    /// <summary>
    /// Filter by application source (e.g., LinkedIn, Website, Referral)
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Filter applications applied after this date
    /// </summary>
    public DateTime? AppliedAfter { get; set; }

    /// <summary>
    /// Filter applications applied before this date
    /// </summary>
    public DateTime? AppliedBefore { get; set; }

    /// <summary>
    /// Filter applications with minimum average review score
    /// </summary>
    public double? MinAverageScore { get; set; }

    /// <summary>
    /// Filter applications with maximum average review score
    /// </summary>
    public double? MaxAverageScore { get; set; }

    /// <summary>
    /// Filter applications that have at least this many reviews
    /// </summary>
    public int? MinReviewCount { get; set; }

    /// <summary>
    /// Filter applications that have interviews scheduled
    /// </summary>
    public bool? HasInterviews { get; set; }
}
