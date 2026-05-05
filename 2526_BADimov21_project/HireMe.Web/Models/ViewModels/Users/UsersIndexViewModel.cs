namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for users list page with search and role filtering
/// </summary>
public class UsersIndexViewModel
{
    public List<UserListItemViewModel> Users { get; set; } = new();
    public string? SearchTerm { get; set; }
    public string? RoleFilter { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
    public int TotalCount { get; set; }
}

