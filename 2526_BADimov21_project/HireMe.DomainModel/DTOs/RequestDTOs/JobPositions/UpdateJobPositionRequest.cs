using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;

/// <summary>
/// Request DTO for updating job position title and description
/// </summary>
public class UpdateJobPositionRequest
{
    [StringLength(100)]
    public string? Title { get; set; }

    public string? Description { get; set; }

    public bool? IsOpen { get; set; }
}
