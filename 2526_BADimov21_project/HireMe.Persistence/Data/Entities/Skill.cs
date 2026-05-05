using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("Name", Name = "UQ__Skills__737584F6DBDE59A5", IsUnique = true)]
/// <summary>
/// Represents a technical or professional skill in the system.
/// Skills can be associated with candidates and job positions.
/// </summary>
public partial class Skill
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [InverseProperty("Skill")]
    public virtual ICollection<CandidateSkill> CandidateSkills { get; set; } = new List<CandidateSkill>();

    [InverseProperty("Skill")]
    public virtual ICollection<JobPositionSkill> JobPositionSkills { get; set; } = new List<JobPositionSkill>();
}
