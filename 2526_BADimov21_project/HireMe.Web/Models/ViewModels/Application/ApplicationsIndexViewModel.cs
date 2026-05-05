using System.ComponentModel.DataAnnotations;
using HireMe.DomainModel.Enums;

namespace HireMe.Web.Models.ViewModels;

/// <summary>
/// View model for the applications list page
/// </summary>
public class ApplicationsIndexViewModel
{
    public List<ApplicationListItemViewModel> Applications { get; set; } = new();
    public ApplicationFilterViewModel Filter { get; set; } = new();
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
    public string? CurrentUserRole { get; set; }
}