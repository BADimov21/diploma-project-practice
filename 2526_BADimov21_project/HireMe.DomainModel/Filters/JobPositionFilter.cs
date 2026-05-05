using HireMe.DomainModel.Base;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering job positions.
/// Supports filtering by status, required skills, and dates.
/// </summary>
public class JobPositionFilter : IFilter
{
    /// <summary>
    /// Filter by whether position is open or closed
    /// </summary>
    public bool? IsOpen { get; set; }

    /// <summary>
    /// Filter by user who created the position
    /// </summary>
    public int? CreatedBy { get; set; }

    /// <summary>
    /// Filter by creator's name (partial match)
    /// </summary>
    public string? CreatedByName { get; set; }

    /// <summary>
    /// Filter positions created after this date
    /// </summary>
    public DateTime? CreatedAfter { get; set; }

    /// <summary>
    /// Filter positions created before this date
    /// </summary>
    public DateTime? CreatedBefore { get; set; }

    /// <summary>
    /// Filter positions closed after this date
    /// </summary>
    public DateTime? ClosedAfter { get; set; }

    /// <summary>
    /// Filter positions closed before this date
    /// </summary>
    public DateTime? ClosedBefore { get; set; }

    /// <summary>
    /// Filter by required skill IDs (position must require at least one)
    /// </summary>
    public List<int>? RequiredSkillIds { get; set; }

    /// <summary>
    /// Filter positions with minimum number of applications
    /// </summary>
    public int? MinApplicationCount { get; set; }

    /// <summary>
    /// Filter positions that have open applications
    /// </summary>
    public bool? HasOpenApplications { get; set; }
}
