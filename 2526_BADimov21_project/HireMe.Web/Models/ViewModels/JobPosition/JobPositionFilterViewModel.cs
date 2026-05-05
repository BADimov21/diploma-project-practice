using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for filtering job positions by various criteria.
/// </summary>
public class JobPositionFilterViewModel
{
    [Display(Name = "Search")]
    public string? SearchTerm { get; set; }

    [Display(Name = "Status")]
    public bool? IsOpen { get; set; }

    [Display(Name = "Created By")]
    public string? CreatedByName { get; set; }

    [Display(Name = "Created After")]
    [DataType(DataType.Date)]
    public DateTime? CreatedAfter { get; set; }

    [Display(Name = "Created Before")]
    [DataType(DataType.Date)]
    public DateTime? CreatedBefore { get; set; }

    [Display(Name = "Required Skills")]
    public List<int>? RequiredSkillIds { get; set; }
}
