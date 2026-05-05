using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace HireMe.Persistence.Data.Entities;

/// <summary>
/// Represents an application user extending ASP.NET Core Identity with custom properties.
/// </summary>
public class ApplicationUser : IdentityUser<int>
{
    /// <summary>
    /// Gets or sets the full name of the user.
    /// </summary>
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    /// <summary>
    /// Gets or sets whether the user account is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the user was created.
    /// </summary>
    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    
    /// <summary>
    /// Gets or sets the collection of application reviews created by this user.
    /// </summary>
    [InverseProperty("ReviewerNavigation")]
    public virtual ICollection<ApplicationReview> ApplicationReviews { get; set; } = new List<ApplicationReview>();

    /// <summary>
    /// Gets or sets the collection of job positions created by this user.
    /// </summary>
    [InverseProperty("CreatedByNavigation")]
    public virtual ICollection<JobPosition> JobPositions { get; set; } = new List<JobPosition>();

    /// <summary>
    /// Gets or sets the collection of interviews conducted by this user as an interviewer.
    /// </summary>
    [InverseProperty("Interviewer")]
    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    /// <summary>
    /// Gets or sets the candidate profile associated with this user account.
    /// </summary>
    [InverseProperty("User")]
    public virtual Candidate? Candidate { get; set; }
}
