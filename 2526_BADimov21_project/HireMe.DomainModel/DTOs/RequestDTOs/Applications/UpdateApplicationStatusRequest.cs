using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.RequestDTOs.Applications;

/// <summary>
/// Request DTO for updating application status in the recruitment workflow
/// </summary>
public class UpdateApplicationStatusRequest
{
    [Required]
    public ApplicationStatus Status { get; set; }
}
