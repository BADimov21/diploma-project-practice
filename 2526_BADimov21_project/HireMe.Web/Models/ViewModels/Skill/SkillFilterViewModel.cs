using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for filtering skills
/// </summary>
public class SkillFilterViewModel
{
    [Display(Name = "Skill Name")]
    public string? Name { get; set; }
}
