using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for candidate education
/// </summary>
public class CandidateEducationViewModel
{
    public int Id { get; set; }
    public int CandidateId { get; set; }
    
    [Required(ErrorMessage = "Учебното заведение е задължително")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Учебното заведение трябва да е между 2 и 200 знака")]
    [Display(Name = "Учебно заведение")]
    public string Institution { get; set; } = null!;

    [Required(ErrorMessage = "Образователната степен е задължителна")]
    [Display(Name = "Образователна степен")]
    public EducationDegree? Degree { get; set; }

    [StringLength(100, ErrorMessage = "Специалността не може да надвишава 100 знака")]
    [Display(Name = "Специалност")]
    public string? FieldOfStudy { get; set; }

    [Required(ErrorMessage = "Началната дата е задължителна")]
    [Display(Name = "Начална дата")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Display(Name = "Крайна дата")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Записан в момента")]
    public bool IsCurrentlyEnrolled { get; set; }

    [StringLength(1000, ErrorMessage = "Описанието не може да надвишава 1000 знака")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Описание")]
    public string? Description { get; set; }
}
