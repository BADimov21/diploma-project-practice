using HireMe.DomainModel.Base;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering interviews.
/// </summary>
public class InterviewFilter : IFilter
{
    /// <summary>
    /// Filter interviews by multiple application IDs.
    /// </summary>
    public List<int>? ApplicationIds { get; set; }

    /// <summary>
    /// Filter by specific application ID
    /// </summary>
    public int? ApplicationId { get; set; }

    /// <summary>
    /// Filter by specific candidate ID
    /// </summary>
    public int? CandidateId { get; set; }

    /// <summary>
    /// Filter by specific interviewer ID
    /// </summary>
    public int? InterviewerId { get; set; }

    /// <summary>
    /// Filter by interviewer name (partial match)
    /// </summary>
    public string? Interviewer { get; set; }

    /// <summary>
    /// Filter interviews scheduled after this date
    /// </summary>
    public DateTime? ScheduledAfter { get; set; }

    /// <summary>
    /// Filter interviews scheduled before this date
    /// </summary>
    public DateTime? ScheduledBefore { get; set; }

    /// <summary>
    /// Filter by completion status
    /// </summary>
    public bool? IsCompleted { get; set; }

    /// <summary>
    /// Filter interviews completed after this date
    /// </summary>
    public DateTime? CompletedAfter { get; set; }

    /// <summary>
    /// Filter interviews completed before this date
    /// </summary>
    public DateTime? CompletedBefore { get; set; }
}
