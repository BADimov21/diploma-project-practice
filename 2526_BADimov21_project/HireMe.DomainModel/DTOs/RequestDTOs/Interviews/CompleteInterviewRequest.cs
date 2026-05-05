using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Interviews;

/// <summary>
/// Request DTO for marking interview as completed with notes and completion date
/// </summary>
public class CompleteInterviewRequest
{
    public string? Notes { get; set; }

    [Required]
    public DateTime CompletedAt { get; set; }
}
