using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for updating application status
/// </summary>
public class UpdateApplicationStatusViewModel
{
    public int ApplicationId { get; set; }
    
    [Required(ErrorMessage = "Моля, изберете статус")]
    [Display(Name = "New Status")]
    public ApplicationStatus NewStatus { get; set; }
    
    public ApplicationStatus CurrentStatus { get; set; }
    public string CandidateName { get; set; } = null!;
    public string JobPositionTitle { get; set; } = null!;
}