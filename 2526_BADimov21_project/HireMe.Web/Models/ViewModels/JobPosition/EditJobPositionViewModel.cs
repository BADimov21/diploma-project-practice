using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for editing an existing job position.
/// </summary>
public class EditJobPositionViewModel
{
    public int Id { get; set; }

    [StringLength(100, ErrorMessage = "Заглавието не може да надвишава 100 знака")]
    [Display(Name = "Заглавие на позицията")]
    public string? Title { get; set; }

    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "Is Open")]
    public bool? IsOpen { get; set; }

    public string CurrentTitle { get; set; } = null!;
    public bool CurrentIsOpen { get; set; }
}
