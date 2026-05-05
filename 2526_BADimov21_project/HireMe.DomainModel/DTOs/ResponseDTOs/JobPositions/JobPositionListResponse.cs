namespace HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;

/// <summary>
/// Response DTO for job position in list view with application count and open status
/// </summary>
public class JobPositionListResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public bool IsOpen { get; set; }
    public int ApplicationCount { get; set; }
}
