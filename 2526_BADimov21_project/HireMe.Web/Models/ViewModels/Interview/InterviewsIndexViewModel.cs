namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for the interviews list page
/// </summary>
public class InterviewsIndexViewModel
{
    public List<InterviewListItemViewModel> Interviews { get; set; } = new();
    public InterviewFilterViewModel Filter { get; set; } = new();
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
    public int UpcomingCount { get; set; }
    public int CompletedCount { get; set; }
    public string? CurrentUserRole { get; set; }
}
