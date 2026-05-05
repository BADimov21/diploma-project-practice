namespace HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;

/// <summary>
/// Response DTO for job position with creator info and status
/// </summary>
public class JobPositionResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public bool IsOpen { get; set; }
    public List<JobPositionSkillResponse>? RequiredSkills { get; set; }
}
