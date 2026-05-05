using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for creating a new job position with title, description, and required skills.
/// </summary>
public class CreateJobPositionViewModel
{
    [Required(ErrorMessage = "Заглавието е задължително")]
    [StringLength(100, ErrorMessage = "Заглавието не може да надвишава 100 знака")]
    [Display(Name = "Заглавие на позицията")]
    public string Title { get; set; } = null!;

    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "Required Skills")]
    public List<JobPositionSkillViewModel> RequiredSkills { get; set; } = new();

    // For dropdown selection
    public List<SkillSelectionViewModel> AvailableSkills { get; set; } = new();
}
