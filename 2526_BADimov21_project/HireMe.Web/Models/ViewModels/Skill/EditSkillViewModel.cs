using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for editing an existing skill
/// </summary>
public class EditSkillViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Наименованието е задължително")]
    [StringLength(100, ErrorMessage = "Наименованието не може да надвишава 100 знака")]
    [Display(Name = "Наименование на умението")]
    public string Name { get; set; } = null!;
}
