using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Interviews;

/// <summary>
/// Request DTO for updating interview schedule and interviewer
/// </summary>
public class UpdateInterviewRequest
{
    public DateTime? ScheduledAt { get; set; }

    public int? InterviewerId { get; set; }

    public string? Notes { get; set; }

    public DateTime? CompletedAt { get; set; }
}
