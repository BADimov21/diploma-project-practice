using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a single user item in list views.
/// </summary>
public class UserListItemViewModel
{
    public int Id { get; set; }
    public int? CandidateId { get; set; }
    
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = null!;
    
    [Display(Name = "Email")]
    public string Email { get; set; } = null!;
    
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }
    
    [Display(Name = "Role")]
    public string Role { get; set; } = null!;
    
    [Display(Name = "Status")]
    public bool IsActive { get; set; }
    
    [Display(Name = "Joined")]
    public DateTime CreatedAt { get; set; }
}
