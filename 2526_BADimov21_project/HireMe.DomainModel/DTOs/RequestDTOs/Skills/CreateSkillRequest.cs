using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Skills;

/// <summary>
/// Request DTO for creating a new skill in the system
/// </summary>
public class CreateSkillRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = null!;
}
