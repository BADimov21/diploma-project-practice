using HireMe.DomainModel.Base;
using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.Filters;

/// <summary>
/// Filter for searching and filtering users.
/// </summary>
public class UserFilter : IFilter
{
    /// <summary>
    /// Filter by email (partial match)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Filter by user role
    /// </summary>
    public UserRole? Role { get; set; }

    /// <summary>
    /// Filter by active status
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// Filter users created after this date
    /// </summary>
    public DateTime? CreatedAfter { get; set; }

    /// <summary>
    /// Filter users created before this date
    /// </summary>
    public DateTime? CreatedBefore { get; set; }
}
