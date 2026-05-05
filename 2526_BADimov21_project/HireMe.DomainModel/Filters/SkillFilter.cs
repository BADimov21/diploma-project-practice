using HireMe.DomainModel.Base;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering skills.
/// </summary>
public class SkillFilter : IFilter
{
    /// <summary>
    /// Filter by skill name (partial match)
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Filter skills used by specific candidate
    /// </summary>
    public int? CandidateId { get; set; }

    /// <summary>
    /// Filter skills required by specific job position
    /// </summary>
    public int? JobPositionId { get; set; }

    /// <summary>
    /// Filter skills that are marked as required in any job position
    /// </summary>
    public bool? IsRequiredInAnyPosition { get; set; }
}
