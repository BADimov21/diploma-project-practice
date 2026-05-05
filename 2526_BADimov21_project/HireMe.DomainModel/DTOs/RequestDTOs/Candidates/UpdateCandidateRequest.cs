using System.ComponentModel.DataAnnotations;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Candidates;

/// <summary>
/// Request DTO for updating candidate CV document and related information
/// </summary>
public class UpdateCandidateRequest
{
    public byte[]? CVData { get; set; }

    [StringLength(255)]
    public string? CVFileName { get; set; }

    [StringLength(100)]
    public string? CVContentType { get; set; }

    public string? Notes { get; set; }
}
