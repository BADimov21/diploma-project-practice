using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[PrimaryKey("JobPositionId", "SkillId")]
/// <summary>
/// Represents the many-to-many relationship between job positions and required skills.
/// Includes whether the skill is required and its weight in candidate ranking.
/// </summary>
public partial class JobPositionSkill
{
    [Key]
    public int JobPositionId { get; set; }

    [Key]
    public int SkillId { get; set; }

    public bool IsRequired { get; set; }

    [Column(TypeName = "decimal(3, 2)")]
    public decimal? Weight { get; set; }

    [ForeignKey("JobPositionId")]
    [InverseProperty("JobPositionSkills")]
    public virtual JobPosition JobPosition { get; set; } = null!;

    [ForeignKey("SkillId")]
    [InverseProperty("JobPositionSkills")]
    public virtual Skill Skill { get; set; } = null!;
}
