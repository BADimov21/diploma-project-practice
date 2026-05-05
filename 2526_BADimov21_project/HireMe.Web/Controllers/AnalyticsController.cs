using HireMe.DomainModel.Filters;
using HireMe.DomainModel.Base;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for displaying recruitment analytics and performance metrics.
/// Implements analytics dashboard with time-to-hire, source effectiveness, and conversion rates.
/// </summary>
[Authorize(Roles = "HR,Admin")]
public partial class AnalyticsController : Controller
{
    private readonly IAnalyticsService _analyticsService;
    private readonly IApplicationService _applicationService;
    private readonly IInterviewService _interviewService;
    private readonly IReviewService _reviewService;
    private readonly IJobPositionService _jobPositionService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(
        IAnalyticsService analyticsService,
        IApplicationService applicationService,
        IInterviewService interviewService,
        IReviewService reviewService,
        IJobPositionService jobPositionService,
        ILogger<AnalyticsController> logger)
    {
        _analyticsService = analyticsService;
        _applicationService = applicationService;
        _interviewService = interviewService;
        _reviewService = reviewService;
        _jobPositionService = jobPositionService;
        _logger = logger;
    }

    // GET: /Analytics/Dashboard
    [HttpGet]
    public IActionResult Dashboard(AnalyticsFilterViewModel filter)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за аналитиката.";
                return RedirectToAction("Index", "Home");
            }

            filter ??= new AnalyticsFilterViewModel();

            // Build analytics filter
            var analyticsFilter = new AnalyticsFilter
            {
                StartDate = filter.StartDate,
                EndDate = filter.EndDate
            };

            // Apply role-based filtering for HR
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира текущият потребител.";
                    return RedirectToAction("Index", "Home");
                }

                analyticsFilter.CreatedBy = currentUserId;
            }

            // If specific job position selected, add it to filter
            if (filter.JobPositionId.HasValue)
            {
                analyticsFilter.JobPositionIds = new List<int> { filter.JobPositionId.Value };
            }
            else if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var matchingJobPositionIds = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
                {
                    FreeTextSearch = filter.SearchTerm
                })
                .Select(jp => jp.Id)
                .ToList();

                analyticsFilter.JobPositionIds = matchingJobPositionIds;
            }

            // Get dashboard stats
            var dashboardStats = _analyticsService.GetDashboardStats(analyticsFilter);

            // Get application funnel
            var funnelData = _analyticsService.GetApplicationFunnel(analyticsFilter).ToList();

            // Get source effectiveness: "How did you hear about us?"
            var sourceEffectiveness = _analyticsService.GetSourceEffectiveness(analyticsFilter)
                .OrderByDescending(s => s.ConversionRate)
                .Take(8)
                .ToList();

            // Get job position IDs for HR users to filter recent activities
            List<int>? hrJobPositionIds = null;
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int currentUserId))
                {
                    hrJobPositionIds = _jobPositionService.GetAll(new HireMe.DomainModel.Base.BaseFilter<HireMe.DomainModel.Filters.JobPositionFilter>
                    {
                        Filter = new HireMe.DomainModel.Filters.JobPositionFilter { CreatedBy = currentUserId }
                    }).Select(jp => jp.Id).ToList();
                }
            }

            // Get recent activities
            var recentApplications = _applicationService.GetAll(new HireMe.DomainModel.Base.BaseFilter<HireMe.DomainModel.Filters.ApplicationFilter>
            {
                Filter = new HireMe.DomainModel.Filters.ApplicationFilter
                {
                    AppliedAfter = DateTime.Now.AddDays(-7)
                },
                PageSize = 100 // Get more to filter
            }).OrderByDescending(a => a.AppliedAt).ToList();

            // Filter applications for HR users
            if (hrJobPositionIds is not null && hrJobPositionIds.Any())
            {
                recentApplications = recentApplications
                    .Where(a => hrJobPositionIds.Contains(a.JobPositionId))
                    .Take(5)
                    .ToList();
            }
            else
            {
                recentApplications = recentApplications.Take(5).ToList();
            }

            var recentInterviews = _interviewService.GetAll(new HireMe.DomainModel.Base.BaseFilter<HireMe.DomainModel.Filters.InterviewFilter>
            {
                Filter = new HireMe.DomainModel.Filters.InterviewFilter
                {
                    ScheduledAfter = DateTime.Now.AddDays(-7)
                },
                PageSize = 100 // Get more to filter
            }).OrderByDescending(i => i.ScheduledAt).ToList();

            // Filter interviews for HR users
            if (hrJobPositionIds is not null && hrJobPositionIds.Any())
            {
                // Get application IDs for HR's job positions
                var hrApplicationIds = _applicationService.GetAll(new HireMe.DomainModel.Base.BaseFilter<HireMe.DomainModel.Filters.ApplicationFilter>
                {
                    Filter = new HireMe.DomainModel.Filters.ApplicationFilter()
                }).Where(a => hrJobPositionIds.Contains(a.JobPositionId))
                  .Select(a => a.Id)
                  .ToList();

                recentInterviews = recentInterviews
                    .Where(i => hrApplicationIds.Contains(i.ApplicationId))
                    .Take(5)
                    .ToList();
            }
            else
            {
                recentInterviews = recentInterviews.Take(5).ToList();
            }

            // Build recent activities list
            var recentActivities = new List<RecentActivityItemViewModel>();

            foreach (var app in recentApplications)
            {
                recentActivities.Add(new RecentActivityItemViewModel
                {
                    Type = "Application",
                    Description = $"{app.CandidateName} кандидатства за {app.JobPositionTitle}",
                    Timestamp = app.AppliedAt,
                    IconClass = "bi-file-earmark-text-fill",
                    BadgeClass = "bg-primary"
                });
            }

            foreach (var interview in recentInterviews)
            {
                recentActivities.Add(new RecentActivityItemViewModel
                {
                    Type = "Interview",
                    Description = $"Насрочено интервю с {interview.CandidateName}",
                    Timestamp = interview.ScheduledAt,
                    IconClass = "bi-calendar-event-fill",
                    BadgeClass = "bg-info"
                });
            }

            recentActivities = recentActivities.OrderByDescending(a => a.Timestamp).Take(10).ToList();

            // Build view model
            var viewModel = new DashboardViewModel
            {
                TotalJobPositions = dashboardStats.TotalJobPositions,
                OpenJobPositions = dashboardStats.OpenJobPositions,
                ClosedJobPositions = dashboardStats.ClosedJobPositions,
                TotalApplications = dashboardStats.TotalApplications,
                NewApplicationsToday = dashboardStats.NewApplicationsToday,
                TotalCandidates = dashboardStats.TotalCandidates,
                InterviewsScheduled = dashboardStats.InterviewsScheduled,
                OffersExtended = dashboardStats.OffersExtended,
                CandidatesHired = dashboardStats.CandidatesHired,
                AverageTimeToHire = dashboardStats.AverageTimeToHire,
                OverallConversionRate = dashboardStats.OverallConversionRate,
                ApplicationFunnel = funnelData.Select(f => new FunnelStageViewModel
                {
                    Status = TranslateApplicationStatus(f.Status.ToString()),
                    SortOrder = GetStatusSortOrder(f.Status.ToString()),
                    Count = f.Count,
                    Percentage = f.Percentage,
                    DropOffRate = f.DropOffRate,
                    BadgeClass = GetStatusBadgeClass(f.Status.ToString())
                }).ToList(),
                SourceEffectiveness = sourceEffectiveness.Select(s => new SourceEffectivenessItemViewModel
                {
                    Source = TranslateSource(s.Source),
                    TotalApplications = s.TotalApplications,
                    HiredCount = s.HiredCount,
                    HireRate = s.HireRate,
                    AverageReviewScore = s.AverageReviewScore
                }).ToList(),
                RecentActivities = recentActivities,
                Filter = filter,
                CurrentUserRole = User.IsInRole("Admin") ? "Admin" : "HR"
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading analytics dashboard");
            TempData["ErrorMessage"] = "Възникна грешка при зареждане на таблото.";
            return RedirectToAction("Index", "Home");
        }
    }

}
