using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("CandidateId", Name = "IX_CandidateEducation_CandidateId")]
/// <summary>
/// Represents educational background for a candidate.
/// Contains degree, institution, field of study, and date information.
/// </summary>
public partial class CandidateEducation
{
    [Key]
    public int Id { get; set; }

    public int CandidateId { get; set; }

    [StringLength(100)]
    public string Institution { get; set; } = null!;

    [StringLength(100)]
    public string Degree { get; set; } = null!;

    [StringLength(100)]
    public string? FieldOfStudy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime StartDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? EndDate { get; set; }

    public bool IsCurrentlyEnrolled { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("CandidateId")]
    [InverseProperty("CandidateEducations")]
    public virtual Candidate Candidate { get; set; } = null!;
}
