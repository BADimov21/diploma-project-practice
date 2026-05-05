using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("UserId", Name = "IX_Candidates_UserId", IsUnique = true)]
/// <summary>
/// Represents a candidate profile with CV document, skills, education, and notes.
/// Linked to an ApplicationUser account.
/// </summary>
public partial class Candidate
{
    [Key]
    public int Id { get; set; }

    public int UserId { get; set; }

    public byte[]? CVData { get; set; }

    [StringLength(255)]
    public string? CVFileName { get; set; }

    [StringLength(100)]
    public string? CVContentType { get; set; }

    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Candidate")]
    public virtual ApplicationUser User { get; set; } = null!;

    [InverseProperty("Candidate")]
    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    [InverseProperty("Candidate")]
    public virtual ICollection<CandidateSkill> CandidateSkills { get; set; } = new List<CandidateSkill>();

    [InverseProperty("Candidate")]
    public virtual ICollection<CandidateEducation> CandidateEducations { get; set; } = new List<CandidateEducation>();

    [InverseProperty("Candidate")]
    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();
}
