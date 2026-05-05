using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single application in the list
/// </summary>
public class ApplicationListItemViewModel
{
    public int Id { get; set; }
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string CandidateEmail { get; set; } = null!;
    public int JobPositionId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public ApplicationStatus Status { get; set; }
    public string StatusDisplayName { get; set; } = null!;
    public string StatusBadgeClass { get; set; } = null!;
    public string? Source { get; set; }
    public DateTime AppliedAt { get; set; }
    public double? AverageScore { get; set; }
    public int ReviewCount { get; set; }
}
