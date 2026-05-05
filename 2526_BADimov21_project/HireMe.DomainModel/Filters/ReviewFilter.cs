using HireMe.DomainModel.Base;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering application reviews.
/// </summary>
public class ReviewFilter : IFilter
{
    /// <summary>
    /// Filter reviews by multiple application IDs.
    /// </summary>
    public List<int>? ApplicationIds { get; set; }

    /// <summary>
    /// Filter by specific application ID
    /// </summary>
    public int? ApplicationId { get; set; }

    /// <summary>
    /// Filter by specific reviewer ID
    /// </summary>
    public int? ReviewerId { get; set; }

    /// <summary>
    /// Filter by minimum score
    /// </summary>
    public int? MinScore { get; set; }

    /// <summary>
    /// Filter by maximum score
    /// </summary>
    public int? MaxScore { get; set; }

    /// <summary>
    /// Filter reviews created after this date
    /// </summary>
    public DateTime? ReviewedAfter { get; set; }

    /// <summary>
    /// Filter reviews created before this date
    /// </summary>
    public DateTime? ReviewedBefore { get; set; }

    /// <summary>
    /// Filter reviews that have comments
    /// </summary>
    public bool? HasComment { get; set; }
}
