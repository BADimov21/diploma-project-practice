namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for user selection in dropdown lists.
/// </summary>
public class UserSelectionViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
}
