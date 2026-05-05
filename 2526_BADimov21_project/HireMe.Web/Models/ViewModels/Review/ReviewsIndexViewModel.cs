namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for the reviews list page
/// </summary>
public class ReviewsIndexViewModel
{
    public List<ReviewListItemViewModel> Reviews { get; set; } = new();
    public ReviewFilterViewModel Filter { get; set; } = new();
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
    public double AverageScore { get; set; }
    public string? CurrentUserRole { get; set; }
}
