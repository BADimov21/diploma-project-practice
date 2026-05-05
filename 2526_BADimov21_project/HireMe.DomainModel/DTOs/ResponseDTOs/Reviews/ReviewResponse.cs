namespace HireMe.DomainModel.DTOs.ResponseDTOs.Reviews;

/// <summary>
/// Response DTO for application review with reviewer, score, and comments
/// </summary>
public class ReviewResponse
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public int ReviewerId { get; set; }
    public string ReviewerName { get; set; } = null!;
    public int Score { get; set; }
    public string? Comment { get; set; }
    public DateTime ReviewedAt { get; set; }
}
