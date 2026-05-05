using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for creating a new candidate
/// </summary>
public class CandidateCreateViewModel
{
    [Required(ErrorMessage = "Потребителят е задължителен")]
    [Display(Name = "User")]
    public int UserId { get; set; }

    [DataType(DataType.MultilineText)]
    [Display(Name = "About Me")]
    public string? Notes { get; set; }
}
