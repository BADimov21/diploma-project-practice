using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for application details page
/// </summary>
public class ApplicationDetailsViewModel
{
    public int Id { get; set; }
    
    // Candidate Information
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string CandidateEmail { get; set; } = null!;
    public string? CandidatePhone { get; set; }
    public bool HasCandidateCV { get; set; }
    
    // Job Position Information
    public int JobPositionId { get; set; }
    public string JobPositionTitle { get; set; } = null!;
    public string JobPositionDescription { get; set; } = null!;
    public bool JobPositionIsOpen { get; set; }
    public int JobPositionCreatedBy { get; set; }
    
    // Application Information
    public ApplicationStatus Status { get; set; }
    public string StatusDisplayName { get; set; } = null!;
    public string StatusBadgeClass { get; set; } = null!;
    public string? Source { get; set; }
    public DateTime AppliedAt { get; set; }
    
    // Review Information
    public double? AverageScore { get; set; }
    public int ReviewCount { get; set; }
    
    // Status change availability
    public bool CanChangeStatus { get; set; }
    public List<ApplicationStatus> AvailableStatusTransitions { get; set; } = new();

    // Current user review info (for HR/Admin)
    public int? CurrentUserReviewId { get; set; }
    public bool HasCurrentUserReviewed => CurrentUserReviewId.HasValue;

    // Existing interview info
    public int? ExistingInterviewId { get; set; }
    public bool HasExistingInterview => ExistingInterviewId.HasValue;
}
