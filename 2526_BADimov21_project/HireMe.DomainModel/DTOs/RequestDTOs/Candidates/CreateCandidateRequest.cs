using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Candidates;

/// <summary>
/// Request DTO for creating a new candidate profile with CV document
/// </summary>
public class CreateCandidateRequest
{
    [Required]
    public int UserId { get; set; }

    public byte[]? CVData { get; set; }

    [StringLength(255)]
    public string? CVFileName { get; set; }

    [StringLength(100)]
    public string? CVContentType { get; set; }

    public string? Notes { get; set; }
}
