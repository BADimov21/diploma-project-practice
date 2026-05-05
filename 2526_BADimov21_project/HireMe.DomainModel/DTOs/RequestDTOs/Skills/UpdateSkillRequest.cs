using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Skills;

/// <summary>
/// Request DTO for updating skill name
/// </summary>
public class UpdateSkillRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = null!;
}
