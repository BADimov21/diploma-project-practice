using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

[Index("ScheduledAt", Name = "IX_Interviews_ScheduledAt")]
[Index("CandidateId", Name = "IX_Interviews_CandidateId")]
[Index("InterviewerId", Name = "IX_Interviews_InterviewerId")]
/// <summary>
/// Represents a scheduled interview between a candidate and an interviewer.
/// Tracks scheduled time, completion status, and interview notes.
/// </summary>
public partial class Interview
{
    [Key]
    public int Id { get; set; }

    public int ApplicationId { get; set; }

    public int CandidateId { get; set; }

    public int InterviewerId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime ScheduledAt { get; set; }

    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CompletedAt { get; set; }

    [ForeignKey("ApplicationId")]
    [InverseProperty("Interviews")]
    public virtual Application Application { get; set; } = null!;

    [ForeignKey("CandidateId")]
    [InverseProperty("Interviews")]
    public virtual Candidate Candidate { get; set; } = null!;

    [ForeignKey("InterviewerId")]
    [InverseProperty("Interviews")]
    public virtual ApplicationUser Interviewer { get; set; } = null!;
}
