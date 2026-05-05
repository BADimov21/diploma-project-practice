using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("IsOpen", Name = "IX_JobPositions_IsOpen")]
/// <summary>
/// Represents a job opening/position in the company.
/// Contains job details, required skills, and tracks open/closed status.
/// </summary>
public partial class JobPosition
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ClosedAt { get; set; }

    public bool IsOpen { get; set; }

    [InverseProperty("JobPosition")]
    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    [ForeignKey("CreatedBy")]
    [InverseProperty("JobPositions")]
    public virtual ApplicationUser CreatedByNavigation { get; set; } = null!;

    [InverseProperty("JobPosition")]
    public virtual ICollection<JobPositionSkill> JobPositionSkills { get; set; } = new List<JobPositionSkill>();
}
