using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for adding a skill to a candidate
/// </summary>
public class AddCandidateSkillViewModel
{
    public int CandidateId { get; set; }
    
    [Required(ErrorMessage = "Моля, въведете наименование на умението")]
    [StringLength(100, ErrorMessage = "Наименованието не може да надвишава 100 знака")]
    [Display(Name = "Наименование на умението")]
    public string SkillName { get; set; } = null!;

    [Display(Name = "Started Date")]
    [DataType(DataType.Date)]
    public DateTime? StartedSkillAt { get; set; }
}
