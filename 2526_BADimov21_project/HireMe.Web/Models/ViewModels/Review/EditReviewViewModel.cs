using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for editing a review
/// </summary>
public class EditReviewViewModel
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Оценката е задължителна")]
    [Range(1, 10, ErrorMessage = "Оценката трябва да е между 1 и 10")]
    [Display(Name = "Оценка (1-10)")]
    public int Score { get; set; }
    
    [Display(Name = "Коментари")]
    [StringLength(2000, ErrorMessage = "Коментарите не могат да надвишават 2000 знака")]
    [DataType(DataType.MultilineText)]
    public string? Comment { get; set; }
    
    // For display purposes - not validated during binding
    public int ApplicationId { get; set; }
    public string? CandidateName { get; set; }
    public string? JobPositionTitle { get; set; }
    public DateTime ReviewedAt { get; set; }
}
