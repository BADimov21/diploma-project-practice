using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Hubs;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.SignalR;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing job applications.
/// Provides functionality for viewing, filtering, and updating application statuses.
/// </summary>
[Authorize]
public partial class ApplicationsController : Controller
{
    private readonly IApplicationService _applicationService;
    private readonly IJobPositionService _jobPositionService;
    private readonly ICandidateService _candidateService;
    private readonly INotificationService _notificationService;
    private readonly IReviewService _reviewService;
    private readonly IInterviewService _interviewService;
    private readonly ILogger<ApplicationsController> _logger;

    public ApplicationsController(
        IApplicationService applicationService,
        IJobPositionService jobPositionService,
        ICandidateService candidateService,
        INotificationService notificationService,
        IReviewService reviewService,
        IInterviewService interviewService,
        ILogger<ApplicationsController> logger)
    {
        _applicationService = applicationService;
        _jobPositionService = jobPositionService;
        _candidateService = candidateService;
        _notificationService = notificationService;
        _reviewService = reviewService;
        _interviewService = interviewService;
        _logger = logger;
    }

    // GET: /Applications
    [HttpGet]
    public IActionResult Index(ApplicationFilterViewModel filter, int page = 1, int pageSize = 10)
    {
        try
        {
            filter ??= new ApplicationFilterViewModel();
            page = Math.Max(page, 1);
            pageSize = Math.Max(pageSize, 1);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction("Index", "Home");
            }

            var currentUserRole = GetCurrentUserRole();
            
            // Build filter based on user role
            var applicationFilter = new ApplicationFilter
            {
                JobPositionTitle = filter.JobPositionTitle,
                Status = filter.Status,
                Source = filter.Source,
                AppliedAfter = filter.AppliedAfter,
                AppliedBefore = filter.AppliedBefore,
                MinAverageScore = filter.MinAverageScore
            };

            // Role-based filtering
            if (User.IsInRole("Candidate"))
            {
                // Candidates see only their own applications
                var candidate = GetCandidateByUserId(currentUserId);
                
                _logger.LogInformation("Candidate lookup for UserId {UserId}: {Found}", 
                    currentUserId, candidate is not null ? $"Found CandidateId={candidate.Id}" : "Not found");
                
                if (candidate is null)
                {
                    // No candidate profile yet, no applications
                    return View(new ApplicationsIndexViewModel
                    {
                        Applications = new(),
                        Filter = filter,
                        TotalCount = 0,
                        Pagination = new PaginationViewModel
                        {
                            CurrentPage = page,
                            PageSize = pageSize,
                            TotalItems = 0
                        },
                        CurrentUserRole = currentUserRole
                    });
                }
                
                applicationFilter.CandidateId = candidate.Id;
                _logger.LogInformation("Filtering applications by CandidateId={CandidateId}", candidate.Id);
            }
            else if (User.IsInRole("HR"))
            {
                // HR sees applications for their job positions
                var hrJobPositionIds = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
                {
                    Filter = new JobPositionFilter
                    {
                        CreatedBy = currentUserId
                    }
                }).Select(jp => jp.Id).ToList();

                if (!hrJobPositionIds.Any())
                {
                    // HR has no positions, no applications
                    return View(new ApplicationsIndexViewModel
                    {
                        Applications = new(),
                        Filter = filter,
                        TotalCount = 0,
                        Pagination = new PaginationViewModel
                        {
                            CurrentPage = page,
                            PageSize = pageSize,
                            TotalItems = 0
                        },
                        CurrentUserRole = currentUserRole
                    });
                }
                applicationFilter.JobPositionIds = hrJobPositionIds;
            }
            else if (User.IsInRole("Admin") || User.IsInRole("RecruiterAssistant"))
            {
                // Admin sees all applications (no additional filtering needed)
            }

            var baseFilter = new BaseFilter<ApplicationFilter>
            {
                FreeTextSearch = filter.SearchTerm,
                Filter = applicationFilter,
                Page = page,
                PageSize = pageSize
            };

            var applicationsQuery = _applicationService.GetFiltered(baseFilter)
                .OrderByDescending(a => a.AppliedAt)
                .ThenByDescending(a => a.Id);
            var totalCount = applicationsQuery.Count();
            var applicationsList = applicationsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new ApplicationsIndexViewModel
            {
                Applications = applicationsList.Select(a => new ApplicationListItemViewModel
                {
                    Id = a.Id,
                    CandidateId = a.CandidateId,
                    CandidateName = a.CandidateName,
                    CandidateEmail = a.CandidateEmail,
                    JobPositionId = a.JobPositionId,
                    JobPositionTitle = a.JobPositionTitle,
                    Status = a.Status,
                    StatusDisplayName = GetStatusDisplayName(a.Status),
                    StatusBadgeClass = GetStatusBadgeClass(a.Status),
                    Source = a.Source,
                    AppliedAt = a.AppliedAt,
                    AverageScore = a.AverageScore,
                    ReviewCount = a.ReviewCount
                }).ToList(),
                Filter = filter,
                TotalCount = totalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalItems = totalCount
                },
                CurrentUserRole = currentUserRole
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading applications list");
            TempData["ErrorMessage"] = "Грешка при зареждане на кандидатурите.";
            return RedirectToAction("Index", "Home");
        }
    }

    // GET: /Applications/Details/5
    [HttpGet]
    public IActionResult Details(int id)
    {
        try
        {
            var application = GetApplication(id);
            if (application is null)
            {
                TempData["ErrorMessage"] = "Кандидатурата не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            // Check access permissions
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Candidate"))
            {
                // Verify candidate owns this application
                var candidate = GetCandidateByUserId(currentUserId);
                
                if (candidate is null || application.CandidateId != candidate.Id)
                {
                    TempData["ErrorMessage"] = "Нямате достъп до тази кандидатура.";
                    return RedirectToAction(nameof(Index));
                }
            }
            // Note: HR and Admin can view all applications, but only creators can change status

            // Get candidate details
            var candidateDetails = GetCandidate(application.CandidateId);
            
            // Get job position details
            var jobPositionDetails = GetJobPosition(application.JobPositionId);

            // Determine if user can change status (Admin or HR owner of the position)
            bool canChangeStatus = false;
            if (User.IsInRole("Admin"))
            {
                canChangeStatus = true;
            }
            else if (User.IsInRole("HR") && jobPositionDetails is not null)
            {
                canChangeStatus = jobPositionDetails.CreatedBy == currentUserId;
            }
            else if (User.IsInRole("RecruiterAssistant"))
            {
                canChangeStatus = false;
            }

            _logger.LogInformation(
                "Application {ApplicationId} access by User {UserId}: IsAdmin={IsAdmin}, IsHR={IsHR}, JobCreatedBy={JobCreatedBy}, CanChangeStatus={CanChangeStatus}",
                application.Id, currentUserId, User.IsInRole("Admin"), User.IsInRole("HR"), jobPositionDetails?.CreatedBy, canChangeStatus);

            var viewModel = new ApplicationDetailsViewModel
            {
                Id = application.Id,
                CandidateId = application.CandidateId,
                CandidateName = application.CandidateName,
                CandidateEmail = application.CandidateEmail,
                CandidatePhone = candidateDetails?.Phone,
                HasCandidateCV = candidateDetails?.HasCV ?? false,
                JobPositionId = application.JobPositionId,
                JobPositionTitle = application.JobPositionTitle,
                JobPositionDescription = jobPositionDetails?.Description ?? "",
                JobPositionIsOpen = jobPositionDetails?.IsOpen ?? false,
                JobPositionCreatedBy = jobPositionDetails?.CreatedBy ?? 0,
                Status = application.Status,
                StatusDisplayName = GetStatusDisplayName(application.Status),
                StatusBadgeClass = GetStatusBadgeClass(application.Status),
                Source = application.Source,
                AppliedAt = application.AppliedAt,
                AverageScore = application.AverageScore,
                ReviewCount = application.ReviewCount,
                CanChangeStatus = canChangeStatus,
                AvailableStatusTransitions = GetAvailableStatusTransitions(application.Id, application.Status)
            };

            var existingInterview = _interviewService.GetAll(new BaseFilter<InterviewFilter>
            {
                Filter = new InterviewFilter { ApplicationId = application.Id }
            })
                .OrderByDescending(i => i.ScheduledAt)
                .FirstOrDefault();
            viewModel.ExistingInterviewId = existingInterview?.Id;

            // Check if current user already has a review for this application
            if (canChangeStatus)
            {
                var existingReview = _reviewService.GetAll(new BaseFilter<ReviewFilter>
                {
                    Filter = new ReviewFilter
                    {
                        ApplicationId = application.Id,
                        ReviewerId = currentUserId
                    }
                }).FirstOrDefault();
                viewModel.CurrentUserReviewId = existingReview?.Id;
            }

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading application details for ID {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на детайлите.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Applications/UpdateStatus
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateStatus(int id, ApplicationStatus? newStatus)
    {
        try
        {
            if (!newStatus.HasValue)
            {
                TempData["ErrorMessage"] = "Моля, изберете валиден нов статус.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            if (TryUpdateApplicationStatus(id, newStatus.Value, currentUserId, out var errorMessage))
            {
                TempData["SuccessMessage"] = $"Статусът на кандидатурата е актуализиран на {GetStatusDisplayName(newStatus.Value)}.";
            }
            else
            {
                TempData["ErrorMessage"] = errorMessage;
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for application {Id}", id);
            TempData["ErrorMessage"] = "Грешка при актуализиране на статуса.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // POST: /Applications/BulkUpdateStatus
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult BulkUpdateStatus(int[] selectedApplicationIds, ApplicationStatus? newStatus)
    {
        try
        {
            var ids = selectedApplicationIds?.Distinct().ToList() ?? new List<int>();
            if (!ids.Any())
            {
                TempData["ErrorMessage"] = "Моля, изберете поне една кандидатура.";
                return RedirectToAction(nameof(Index));
            }

            if (!newStatus.HasValue)
            {
                TempData["ErrorMessage"] = "Моля, изберете валиден нов статус за груповата промяна.";
                return RedirectToAction(nameof(Index));
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            var updatedCount = 0;
            var failedCount = 0;
            var sampleErrors = new List<string>();

            foreach (var applicationId in ids)
            {
                if (TryUpdateApplicationStatus(applicationId, newStatus.Value, currentUserId, out var errorMessage))
                {
                    updatedCount++;
                }
                else
                {
                    failedCount++;
                    if (!string.IsNullOrWhiteSpace(errorMessage) && sampleErrors.Count < 3)
                    {
                        sampleErrors.Add(errorMessage);
                    }
                }
            }

            if (updatedCount > 0)
            {
                TempData["SuccessMessage"] = $"Актуализирани са {updatedCount} кандидатур{(updatedCount == 1 ? "а" : "и")} до {GetStatusDisplayName(newStatus.Value)}.";
            }

            if (failedCount > 0)
            {
                var details = sampleErrors.Any() ? $" Примери: {string.Join(" ", sampleErrors)}" : string.Empty;
                TempData["InfoMessage"] = $"Пропуснати са {failedCount} кандидатур{(failedCount == 1 ? "а" : "и")}.{details}";
            }

            if (updatedCount == 0 && failedCount > 0)
            {
                TempData["ErrorMessage"] = sampleErrors.FirstOrDefault() ?? "Неуспешна групова актуализация на кандидатурите.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk updating application statuses");
            TempData["ErrorMessage"] = "Грешка при групово актуализиране на кандидатурите.";
            return RedirectToAction(nameof(Index));
        }
    }

}
