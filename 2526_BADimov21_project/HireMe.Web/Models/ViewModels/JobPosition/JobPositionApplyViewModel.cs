using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for applying to a job position, includes CV upload and candidate profile information.
/// </summary>
public class JobPositionApplyViewModel
{
    public int JobPositionId { get; set; }
    
    [BindNever]
    public string JobPositionTitle { get; set; } = null!;
    
    [BindNever]
    public string? JobPositionDescription { get; set; }
    
    [BindNever]
    public List<string> RequiredSkills { get; set; } = new();
    
    [Display(Name = "CV/Resume (PDF)")]
    public IFormFile? CVFile { get; set; }
    
    public int? ExistingCandidateId { get; set; }
    public bool HasExistingCV { get; set; }
    
    [BindNever]
    public bool HasCandidateProfile { get; set; }

    [Required(ErrorMessage = "Моля, изберете как разбрахте за нас")]
    [Display(Name = "Как разбрахте за нас?")]
    public ApplicationSource? Source { get; set; }

    [Required(ErrorMessage = "Моля, въведете опит по специалността")]
    [Range(0, 50, ErrorMessage = "Опитът трябва да е между 0 и 50 години")]
    [Display(Name = "Опит по специалността (години)")]
    public int? RelevantExperienceYears { get; set; }
}
