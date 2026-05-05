namespace HireMe.DomainModel.DTOs.ResponseDTOs.Skills;

/// <summary>
/// Response DTO for skill with optional years of experience
/// </summary>
public class SkillResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int? YearsOfExperience { get; set; }
}
