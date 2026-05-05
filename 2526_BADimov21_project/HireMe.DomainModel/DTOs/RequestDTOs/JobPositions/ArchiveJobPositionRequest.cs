namespace HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;

/// <summary>
/// Request DTO for archiving (closing) a job position
/// </summary>
public class ArchiveJobPositionRequest
{
    public DateTime? ClosedAt { get; set; }
}
