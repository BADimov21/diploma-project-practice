namespace HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

/// <summary>
/// Response DTO for candidate in list view with basic info and experience
/// </summary>
public class CandidateListResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int? YearsOfExperience { get; set; }
    public DateTime CreatedAt { get; set; }
}
