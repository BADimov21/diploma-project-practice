using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Reviews;

/// <summary>
/// Request DTO for creating a new application review with score (0-10) and comments
/// </summary>
public class CreateReviewRequest
{
    [Required]
    public int ApplicationId { get; set; }

    [Required]
    [Range(1, 10)]
    public int Score { get; set; }

    public string? Comment { get; set; }
}
