using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[PrimaryKey("CandidateId", "SkillId")]
/// <summary>
/// Represents the many-to-many relationship between candidates and their skills.
/// Tracks when the candidate started using each skill.
/// </summary>
public partial class CandidateSkill
{
    [Key]
    public int CandidateId { get; set; }

    [Key]
    public int SkillId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? StartedSkillAt { get; set; }

    [ForeignKey("CandidateId")]
    [InverseProperty("CandidateSkills")]
    public virtual Candidate Candidate { get; set; } = null!;

    [ForeignKey("SkillId")]
    [InverseProperty("CandidateSkills")]
    public virtual Skill Skill { get; set; } = null!;
}
