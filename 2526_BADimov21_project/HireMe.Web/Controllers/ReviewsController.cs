using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Reviews;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Entities;
using HireMe.Web.Models.ViewModels;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing application reviews and assessments.
/// Provides functionality for creating, editing, and viewing candidate reviews.
/// </summary>
[Authorize(Roles = "HR,Admin")]
public partial class ReviewsController : Controller
{
    private readonly IReviewService _reviewService;
    private readonly IApplicationService _applicationService;
    private readonly IJobPositionService _jobPositionService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;
    private readonly ILogger<ReviewsController> _logger;

    public ReviewsController(
        IReviewService reviewService,
        IApplicationService applicationService,
        IJobPositionService jobPositionService,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService,
        ILogger<ReviewsController> logger)
    {
        _reviewService = reviewService;
        _applicationService = applicationService;
        _jobPositionService = jobPositionService;
        _userManager = userManager;
        _notificationService = notificationService;
        _logger = logger;
    }

    // GET: /Reviews
    [HttpGet]
    public IActionResult Index(ReviewFilterViewModel filter, int page = 1, int pageSize = 10)
    {
        try
        {
            filter ??= new ReviewFilterViewModel();
            page = Math.Max(page, 1);
            pageSize = Math.Max(pageSize, 1);

            if (!TryGetCurrentUserId(out int currentUserId, out var currentUserError))
            {
                TempData["ErrorMessage"] = currentUserError;
                return RedirectToAction("Index", "Home");
            }

            var currentUserRole = User.IsInRole("Admin") ? "Admin" : "HR";
            
            // Build filter
            var reviewFilter = new ReviewFilter
            {
                ApplicationId = filter.ApplicationId,
                MinScore = filter.MinScore,
                MaxScore = filter.MaxScore,
                ReviewedAfter = filter.ReviewedAfter,
                ReviewedBefore = filter.ReviewedBefore,
                HasComment = filter.HasComment
            };

            List<int>? hrApplicationIds = null;

            // Get all reviews
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var hrJobPositionIds = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
                {
                    Filter = new JobPositionFilter
                    {
                        CreatedBy = currentUserId
                    }
                }).Select(jp => jp.Id).ToList();

                if (!hrJobPositionIds.Any())
                {
                    return View(new ReviewsIndexViewModel
                    {
                        Reviews = new(),
                        Filter = filter,
                        TotalCount = 0,
                        Pagination = new PaginationViewModel
                        {
                            CurrentPage = page,
                            PageSize = pageSize,
                            TotalItems = 0
                        },
                        AverageScore = 0,
                        CurrentUserRole = currentUserRole
                    });
                }

                // Filter reviews by applications to HR's positions
                hrApplicationIds = _applicationService.GetFiltered(new BaseFilter<ApplicationFilter>())
                    .Where(a => hrJobPositionIds.Contains(a.JobPositionId))
                    .Select(a => a.Id)
                    .ToList();

                reviewFilter.ApplicationIds = hrApplicationIds;
            }

            var filteredReviews = _reviewService.GetFiltered(new BaseFilter<ReviewFilter>
            {
                FreeTextSearch = filter.SearchTerm,
                Filter = reviewFilter,
                Page = page,
                PageSize = pageSize
            });

            var totalCount = filteredReviews.Count();
            var reviewsList = filteredReviews
                .OrderByDescending(r => r.ReviewedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new ReviewsIndexViewModel
            {
                Reviews = reviewsList.Select(r => BuildReviewListItemViewModel(r, currentUserId)).ToList(),
                Filter = filter,
                TotalCount = totalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalItems = totalCount
                },
                AverageScore = filteredReviews.Any() ? filteredReviews.Average(r => r.Score) : 0,
                CurrentUserRole = currentUserRole
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading reviews list");
            TempData["ErrorMessage"] = "Грешка при зареждане на отзивите.";
            return RedirectToAction("Index", "Home");
        }
    }

    // GET: /Reviews/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var review = GetReview(id);
            if (review is null)
            {
                TempData["ErrorMessage"] = "Отзивът не е намерен.";
                return RedirectToAction(nameof(Index));
            }

            // Check access permissions for HR
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out int currentUserId, out var currentUserError))
                {
                    TempData["ErrorMessage"] = currentUserError;
                    return RedirectToAction(nameof(Index));
                }

                if (!TryEnsureReviewAccess(review.ApplicationId, currentUserId, "Нямате достъп до този отзив.", out var accessError))
                {
                    TempData["ErrorMessage"] = accessError;
                    return RedirectToAction(nameof(Index));
                }
            }

            var applicationDetails = GetApplicationDetails(review.ApplicationId);
            
            // Get reviewer details
            var reviewer = await _userManager.FindByIdAsync(review.ReviewerId.ToString());
            TryGetCurrentUserId(out int currentUserIdForPermissions, out _);

            var viewModel = BuildReviewDetailsViewModel(review, applicationDetails, reviewer, currentUserIdForPermissions);

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading review details for ID {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на детайлите на отзива.";
            return RedirectToAction(nameof(Index));
        }
    }

    // GET: /Reviews/Create?applicationId=5
    [HttpGet]
    public IActionResult Create(int? applicationId)
    {
        try
        {
            var viewModel = new CreateReviewViewModel();

            // Resolve current user ID once
            TryGetCurrentUserId(out int loggedUserId, out _);

            if (applicationId.HasValue)
            {
                // Check if current user already has a review for this application
                if (loggedUserId > 0)
                {
                    var existingReview = GetExistingReview(applicationId.Value, loggedUserId);

                    if (existingReview is not null)
                    {
                        TempData["InfoMessage"] = "Вече сте написали ревю за тази кандидатура. Можете да го редактирате.";
                        return RedirectToAction(nameof(Edit), new { id = existingReview.Id });
                    }
                }

                // Pre-fill with application details
                var application = GetApplicationDetails(applicationId.Value);
                if (application is not null)
                {
                    viewModel.ApplicationId = applicationId.Value;
                    viewModel.CandidateName = application.CandidateName;
                    viewModel.JobPositionTitle = application.JobPositionTitle;
                }
            }
            else
            {
                // Get available applications for dropdown
                if (loggedUserId == 0)
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                int currentUserId = loggedUserId;

                var applications = _applicationService.GetAll(new BaseFilter<ApplicationFilter>());

                // For HR, filter by their positions
                if (User.IsInRole("HR") && !User.IsInRole("Admin"))
                {
                    var hrJobPositionIds = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
                    {
                        Filter = new JobPositionFilter
                        {
                            CreatedBy = currentUserId
                        }
                    }).Select(jp => jp.Id).ToList();

                    applications = applications.Where(a => hrJobPositionIds.Contains(a.JobPositionId));
                }

                viewModel.AvailableApplications = applications
                    .Select(a => new { a.Id, Display = $"{a.CandidateName} - {a.JobPositionTitle}" })
                    .AsEnumerable()
                    .Select(a => (a.Id, a.Display))
                    .ToList();
            }

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading create review page");
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Reviews/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CreateReviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Verify access to application
            var application = GetApplicationDetails(model.ApplicationId);
            if (application is null)
            {
                TempData["ErrorMessage"] = "Кандидатурата не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            // For HR, verify they own the position
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                if (!TryGetCurrentUserId(out int currentUserId, out var currentUserError))
                {
                    TempData["ErrorMessage"] = currentUserError;
                    return RedirectToAction(nameof(Index));
                }

                if (!TryEnsureReviewAccess(application.JobPositionId, currentUserId, "Нямате права да рецензирате тази кандидатура.", out var accessError))
                {
                    TempData["ErrorMessage"] = accessError;
                    return RedirectToAction(nameof(Index));
                }
            }

            // Prevent duplicate reviews: check if this reviewer already has a review for the application
            {
                var uid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(uid) && int.TryParse(uid, out int reviewerId))
                {
                    var duplicate = _reviewService.GetAll(new BaseFilter<ReviewFilter>
                    {
                        Filter = new ReviewFilter
                        {
                            ApplicationId = model.ApplicationId,
                            ReviewerId = reviewerId
                        }
                    }).FirstOrDefault();

                    if (duplicate is not null)
                    {
                        TempData["InfoMessage"] = "Вече сте написали ревю за тази кандидатура. Можете да го редактирате.";
                        return RedirectToAction(nameof(Edit), new { id = duplicate.Id });
                    }
                }
            }

            var dto = new CreateReviewRequest
            {
                ApplicationId = model.ApplicationId,
                Score = model.Score,
                Comment = model.Comment
            };

            var reviewId = _reviewService.Add(dto);
            
            _logger.LogInformation("Review {ReviewId} created for application {ApplicationId} with score {Score}", 
                reviewId, model.ApplicationId, model.Score);
            // Generate notification (would be delivered to candidate in a full persistent notification system)
            _notificationService.CreateReviewNotification(
                model.ApplicationId, model.Score, application.JobPositionTitle ?? "the position");
            TempData["SuccessMessage"] = "Отзивът е изпратен успешно.";
            return RedirectToAction(nameof(Details), new { id = reviewId });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Review creation blocked for application {ApplicationId}", model.ApplicationId);
            TempData["ErrorMessage"] = $"{ex.Message} За да изпратите отзив, трябва да има приключено интервю.";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating review for application {ApplicationId}", model.ApplicationId);
            TempData["ErrorMessage"] = "Грешка при изпращане на отзива.";
            return View(model);
        }
    }

    // GET: /Reviews/Edit/5
    [HttpGet]
    public IActionResult Edit(int id)
    {
        try
        {
            var review = GetReview(id);
            if (review is null)
            {
                TempData["ErrorMessage"] = "Отзивът не е намерен.";
                return RedirectToAction(nameof(Index));
            }

            // Check permissions - only reviewer or admin can edit
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            if (review.ReviewerId != currentUserId && !User.IsInRole("Admin"))
            {
                TempData["ErrorMessage"] = "Нямате права да редактирате този отзив.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Check access permissions for HR
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var application = _applicationService.Get(review.ApplicationId).FirstOrDefault();
                if (application is null)
                {
                    TempData["ErrorMessage"] = "Свързаната кандидатура не е намерена.";
                    return RedirectToAction(nameof(Index));
                }

                var jobPosition = _jobPositionService.Get(application.JobPositionId).FirstOrDefault();
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате достъп да редактирате този отзив.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Get application details
            var applicationDetails = _applicationService.Get(review.ApplicationId).FirstOrDefault();

            var viewModel = new EditReviewViewModel
            {
                Id = review.Id,
                Score = review.Score,
                Comment = review.Comment,
                ApplicationId = review.ApplicationId,
                CandidateName = applicationDetails?.CandidateName ?? "Unknown",
                JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A",
                ReviewedAt = review.ReviewedAt
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading edit form for review {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра за редактиране.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Reviews/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, EditReviewViewModel model)
    {
        // Use the id from the route
        model.Id = id;
        
        if (!ModelState.IsValid)
        {
            // Repopulate display properties for the view
            var reviewForDisplay = GetReview(model.Id);
            if (reviewForDisplay is not null)
            {
                PopulateReviewEditViewModel(model, reviewForDisplay);
            }
            return View(model);
        }

        try
        {
            var review = GetReview(model.Id);
            if (review is null)
            {
                TempData["ErrorMessage"] = "Отзивът не е намерен.";
                return RedirectToAction(nameof(Index));
            }
            
            // Check permissions
            if (!TryGetCurrentUserId(out int currentUserId, out var currentUserError))
            {
                TempData["ErrorMessage"] = currentUserError;
                return RedirectToAction(nameof(Index));
            }

            if (review.ReviewerId != currentUserId && !User.IsInRole("Admin"))
            {
                TempData["ErrorMessage"] = "Нямате права да редактирате този отзив.";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }

            // For HR, verify access
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                if (!TryEnsureReviewAccess(review.ApplicationId, currentUserId, "Нямате права да редактирате този отзив.", out var accessError))
                {
                    TempData["ErrorMessage"] = accessError;
                    return RedirectToAction(nameof(Index));
                }
            }

            var dto = new UpdateReviewRequest
            {
                Score = model.Score,
                Comment = model.Comment
            };
            
            _logger.LogInformation("Updating review {Id} with Score={Score}, Comment={Comment}", 
                model.Id, dto.Score, dto.Comment);

            var success = _reviewService.Edit(model.Id, dto);

            if (success)
            {
                _logger.LogInformation("Review {ReviewId} updated", model.Id);
                TempData["SuccessMessage"] = "Отзивът е актуализиран успешно.";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            else
            {
                // Repopulate display properties
                PopulateReviewEditViewModel(model, review);
                
                TempData["ErrorMessage"] = "Неуспешна актуализация на отзива.";
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating review {Id}", model.Id);
            
            // Repopulate display properties
            var reviewForError = GetReview(model.Id);
            if (reviewForError is not null)
            {
                PopulateReviewEditViewModel(model, reviewForError);
            }
            
            TempData["ErrorMessage"] = "Грешка при актуализиране на отзива.";
            return View(model);
        }
    }

    // POST: /Reviews/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        try
        {
            if (!TryGetCurrentUserId(out int currentUserId, out var currentUserError))
            {
                TempData["ErrorMessage"] = currentUserError;
                return RedirectToAction(nameof(Index));
            }

            if (TryDeleteReview(id, currentUserId, out var errorMessage))
            {
                _logger.LogInformation("Review {ReviewId} deleted", id);
                TempData["SuccessMessage"] = "Отзивът е изтрит успешно.";
            }
            else
            {
                TempData["ErrorMessage"] = errorMessage;
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting review {Id}", id);
            TempData["ErrorMessage"] = "Грешка при изтриване на отзива.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Reviews/BulkDelete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult BulkDelete(int[] selectedReviewIds)
    {
        try
        {
            var ids = selectedReviewIds?.Distinct().ToList() ?? new List<int>();
            if (!ids.Any())
            {
                TempData["ErrorMessage"] = "Моля, изберете поне едно ревю.";
                return RedirectToAction(nameof(Index));
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            var deletedCount = 0;
            var failedCount = 0;
            var sampleErrors = new List<string>();

            foreach (var reviewId in ids)
            {
                if (TryDeleteReview(reviewId, currentUserId, out var errorMessage))
                {
                    deletedCount++;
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

            if (deletedCount > 0)
            {
                TempData["SuccessMessage"] = $"Изтрити са {deletedCount} ревюта.";
            }

            if (failedCount > 0)
            {
                var details = sampleErrors.Any() ? $" Примери: {string.Join(" ", sampleErrors)}" : string.Empty;
                TempData["InfoMessage"] = $"Пропуснати са {failedCount} ревюта.{details}";
            }

            if (deletedCount == 0 && failedCount > 0)
            {
                TempData["ErrorMessage"] = sampleErrors.FirstOrDefault() ?? "Неуспешна групова операция върху ревютата.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk deleting reviews");
            TempData["ErrorMessage"] = "Грешка при групово изтриване на ревютата.";
            return RedirectToAction(nameof(Index));
        }
    }

}
