using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for creating a new skill
/// </summary>
public class CreateSkillViewModel
{
    [Required(ErrorMessage = "Наименованието е задължително")]
    [StringLength(100, ErrorMessage = "Наименованието не може да надвишава 100 знака")]
    [Display(Name = "Наименование на умението")]
    public string Name { get; set; } = null!;
}
