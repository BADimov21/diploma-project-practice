namespace HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;

/// <summary>
/// Response DTO for job position required skill with weight for ranking algorithm
/// </summary>
public class JobPositionSkillResponse
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = null!;
    public bool IsRequired { get; set; }
    public decimal? Weight { get; set; }
}
