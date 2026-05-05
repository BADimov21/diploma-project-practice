using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Reviews;

/// <summary>
/// Request DTO for updating review score and comments
/// </summary>
public class UpdateReviewRequest
{
    [Range(1, 10)]
    public int? Score { get; set; }

    public string? Comment { get; set; }
}
