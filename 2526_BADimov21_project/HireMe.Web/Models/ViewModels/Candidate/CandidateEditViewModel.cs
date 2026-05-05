using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for editing candidate information
/// </summary>
public class CandidateEditViewModel
{
    public int Id { get; set; }
    
    public string FullName { get; set; } = null!;
    
    public string Email { get; set; } = null!;

    [DataType(DataType.MultilineText)]
    [Display(Name = "About Me")]
    public string? Notes { get; set; }

    // CV Management
    [Display(Name = "Upload New CV/Resume (PDF)")]
    public IFormFile? CVFile { get; set; }
    
    public bool HasCV { get; set; }
    
    public string? CVFileName { get; set; }

    // Skills
    public List<CandidateSkillViewModel> Skills { get; set; } = new();
}
