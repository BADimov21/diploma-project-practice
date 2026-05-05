namespace HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

/// <summary>
/// Represents CV file data returned for a candidate profile.
/// </summary>
public class CandidateCvDataResponse
{
    public byte[]? Data { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
}