using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Interviews;

/// <summary>
/// Request DTO for scheduling a new interview with date, time, and interviewer
/// </summary>
public class CreateInterviewRequest
{
    [Required]
    public int ApplicationId { get; set; }

    [Required]
    public int InterviewerId { get; set; }

    [Required]
    public DateTime ScheduledAt { get; set; }

    public string? Notes { get; set; }
}
