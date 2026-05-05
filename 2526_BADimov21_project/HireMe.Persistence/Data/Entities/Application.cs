using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("CandidateId", Name = "IX_Applications_CandidateId")]
[Index("JobPositionId", Name = "IX_Applications_JobPositionId")]
[Index("Status", Name = "IX_Applications_Status")]
/// <summary>
/// Represents a job application submitted by a candidate for a specific job position.
/// Tracks application status throughout the recruitment process.
/// </summary>
public partial class Application
{
    [Key]
    public int Id { get; set; }

    public int CandidateId { get; set; }

    public int JobPositionId { get; set; }

    [StringLength(30)]
    public string Status { get; set; } = null!;

    [StringLength(50)]
    public string? Source { get; set; } 

    [StringLength(30)]
    public string? EducationLevel { get; set; }

    public int? RelevantExperienceYears { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime AppliedAt { get; set; }

    [InverseProperty("Application")]
    public virtual ICollection<ApplicationReview> ApplicationReviews { get; set; } = new List<ApplicationReview>();

    [ForeignKey("CandidateId")]
    [InverseProperty("Applications")]
    public virtual Candidate Candidate { get; set; } = null!;

    [InverseProperty("Application")]
    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    [ForeignKey("JobPositionId")]
    [InverseProperty("Applications")]
    public virtual JobPosition JobPosition { get; set; } = null!;
}
