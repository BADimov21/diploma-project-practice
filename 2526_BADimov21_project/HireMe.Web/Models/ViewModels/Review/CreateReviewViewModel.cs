using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for creating a new review
/// </summary>
public class CreateReviewViewModel
{
    [Required(ErrorMessage = "Кандидатурата е задължителна")]
    [Display(Name = "Кандидатура")]
    public int ApplicationId { get; set; }
    
    [Required(ErrorMessage = "Оценката е задължителна")]
    [Range(1, 10, ErrorMessage = "Оценката трябва да е между 1 и 10")]
    [Display(Name = "Оценка (1-10)")]
    public int Score { get; set; } = 5;
    
    [Display(Name = "Коментари")]
    [StringLength(2000, ErrorMessage = "Коментарите не могат да надвишават 2000 знака")]
    [DataType(DataType.MultilineText)]
    public string? Comment { get; set; }
    
    // For display purposes
    public string? CandidateName { get; set; }
    public string? JobPositionTitle { get; set; }
    
    // Available options for dropdown
    public List<(int Id, string Display)> AvailableApplications { get; set; } = new();
}
