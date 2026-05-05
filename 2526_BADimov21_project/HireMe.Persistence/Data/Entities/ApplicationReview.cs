using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Persistence.Data.Entities;

/// <summary>
/// Represents a review/assessment of a job application by an HR or hiring manager.
/// Contains score (0-10) and comments for candidate evaluation.
/// </summary>
public partial class ApplicationReview
{
    [Key]
    public int Id { get; set; }

    public int ApplicationId { get; set; }

    public int ReviewerId { get; set; }

    public int Score { get; set; }

    public string? Comment { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime ReviewedAt { get; set; }

    [ForeignKey("ApplicationId")]
    [InverseProperty("ApplicationReviews")]
    public virtual Application Application { get; set; } = null!;

    [ForeignKey("ReviewerId")]
    [InverseProperty("ApplicationReviews")]
    public virtual ApplicationUser ReviewerNavigation { get; set; } = null!;
}
