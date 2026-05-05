using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for a skill required by a job position with optional weight for ranking.
/// </summary>
public class JobPositionSkillViewModel
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = null!;
    
    [Display(Name = "Is Required")]
    public bool IsRequired { get; set; } = true;

    [Range(0, 1, ErrorMessage = "Тежестта трябва да е между 0 и 1")]
    [Display(Name = "Weight")]
    public decimal? Weight { get; set; } = 0.5m;
}
