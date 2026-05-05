using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Interviews;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Entities;
using HireMe.Web.Models.ViewModels;
using HireMe.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing interview scheduling and completion.
/// Handles interview CRUD operations and interview completion workflow.
/// </summary>
[Authorize(Roles = "HR,Admin,RecruiterAssistant")]
public partial class InterviewsController : Controller
{
    private readonly IInterviewService _interviewService;
    private readonly IApplicationService _applicationService;
    private readonly ICandidateService _candidateService;
    private readonly IJobPositionService _jobPositionService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;
    private readonly ILogger<InterviewsController> _logger;

    public InterviewsController(
        IInterviewService interviewService,
        IApplicationService applicationService,
        ICandidateService candidateService,
        IJobPositionService jobPositionService,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService,
        ILogger<InterviewsController> logger)
    {
        _interviewService = interviewService;
        _applicationService = applicationService;
        _candidateService = candidateService;
        _jobPositionService = jobPositionService;
        _userManager = userManager;
        _notificationService = notificationService;
        _logger = logger;
    }

    // GET: /Interviews
    [HttpGet]
    [Authorize(Roles="HR,Admin,RecruiterAssistant")]
    public IActionResult Index(InterviewFilterViewModel filter, int page = 1, int pageSize = 10)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за филтриране на интервютата.";
                return RedirectToAction("Index", "Home");
            }

            filter ??= new InterviewFilterViewModel();
            page = Math.Max(page, 1);
            pageSize = Math.Max(pageSize, 1);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction("Index", "Home");
            }

            var currentUserRole = User.IsInRole("Admin")
                ? "Admin"
                : User.IsInRole("RecruiterAssistant")
                    ? "RecruiterAssistant"
                    : "HR";
            
            // Build filter
            var interviewFilter = new InterviewFilter
            {
                ScheduledAfter = filter.ScheduledAfter,
                ScheduledBefore = filter.ScheduledBefore
            };

            // Status filtering
            if (!string.IsNullOrEmpty(filter.Status))
            {
                switch (filter.Status)
                {
                    case "Completed":
                        interviewFilter.IsCompleted = true;
                        break;
                    case "Upcoming":
                        interviewFilter.IsCompleted = false;
                        interviewFilter.ScheduledAfter = DateTime.Now;
                        break;
                    case "Past":
                        interviewFilter.IsCompleted = false;
                        interviewFilter.ScheduledBefore = DateTime.Now;
                        break;
                }
            }

            List<int>? hrApplicationIds = null;

            // Get all interviews
            if ((User.IsInRole("HR") && (!User.IsInRole("Admin") && !User.IsInRole("RecruiterAssistant"))))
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
                    return View(new InterviewsIndexViewModel
                    {
                        Interviews = new(),
                        Filter = filter,
                        TotalCount = 0,
                        UpcomingCount = 0,
                        CompletedCount = 0,
                        Pagination = new PaginationViewModel
                        {
                            CurrentPage = page,
                            PageSize = pageSize,
                            TotalItems = 0
                        },
                        CurrentUserRole = currentUserRole
                    });
                }

                // Filter interviews by applications to HR's positions
                hrApplicationIds = _applicationService.GetFiltered(new BaseFilter<ApplicationFilter>())
                    .Where(a => hrJobPositionIds.Contains(a.JobPositionId))
                    .Select(a => a.Id)
                    .ToList();

                interviewFilter.ApplicationIds = hrApplicationIds;
            }

            var filteredInterviews = _interviewService.GetFiltered(new BaseFilter<InterviewFilter>
            {
                FreeTextSearch = filter.SearchTerm,
                Filter = interviewFilter,
                Page = page,
                PageSize = pageSize
            });

            var totalCount = filteredInterviews.Count();
            var now = DateTime.Now;
            var upcomingCount = filteredInterviews.Count(i => !i.CompletedAt.HasValue && i.ScheduledAt > now);
            var completedCount = filteredInterviews.Count(i => i.CompletedAt.HasValue);

            var interviewsList = filteredInterviews
                .OrderBy(i => i.ScheduledAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new InterviewsIndexViewModel
            {
                Interviews = interviewsList.Select(i =>
                {
                    var isCompleted = i.CompletedAt.HasValue;
                    var isUpcoming = !isCompleted && i.ScheduledAt > now;
                    var isPast = !isCompleted && i.ScheduledAt <= now;

                    // Get application details for job position title
                    var application = GetApplication(i.ApplicationId);

                    return new InterviewListItemViewModel
                    {
                        Id = i.Id,
                        ApplicationId = i.ApplicationId,
                        CandidateId = i.CandidateId,
                        CandidateName = i.CandidateName,
                        InterviewerId = i.InterviewerId,
                        InterviewerName = i.InterviewerName,
                        ScheduledAt = i.ScheduledAt,
                        Notes = i.Notes,
                        CompletedAt = i.CompletedAt,
                        IsCompleted = isCompleted,
                        IsUpcoming = isUpcoming,
                        IsPast = isPast,
                        StatusBadgeClass = isCompleted ? "bg-success" : (isUpcoming ? "bg-primary" : "bg-warning"),
                        StatusText = isCompleted ? "Завършено" : (isUpcoming ? "Предстоящо" : "Просрочено"),
                        JobPositionTitle = application?.JobPositionTitle ?? "N/A"
                    };
                }).ToList(),
                Filter = filter,
                TotalCount = totalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalItems = totalCount
                },
                UpcomingCount = upcomingCount,
                CompletedCount = completedCount,
                CurrentUserRole = currentUserRole
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading interviews list");
            TempData["ErrorMessage"] = "Грешка при зареждане на интервютата.";
            return RedirectToAction("Index", "Home");
        }
    }

    // GET: /Interviews/Details/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin,RecruiterAssistant")]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за интервюто.";
                return RedirectToAction(nameof(Index));
            }

            var interview = GetInterview(id);
            if (interview is null)
            {
                TempData["ErrorMessage"] = "Интервюто не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            // Check access permissions for HR
            if ((User.IsInRole("HR") && (!User.IsInRole("Admin") && !User.IsInRole("RecruiterAssistant"))))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                var application = GetApplication(interview.ApplicationId);
                if (application is null)
                {
                    TempData["ErrorMessage"] = "Свързаната кандидатура не е намерена.";
                    return RedirectToAction(nameof(Index));
                }

                var jobPosition = GetJobPosition(application.JobPositionId);
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате достъп до това интервю.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Get candidate details
            var candidateDetails = GetCandidate(interview.CandidateId);
            
            // Get application details
            var applicationDetails = GetApplication(interview.ApplicationId);
            
            // Get interviewer details
            var interviewer = await _userManager.FindByIdAsync(interview.InterviewerId.ToString());

            var now = DateTime.Now;
            var isCompleted = interview.CompletedAt.HasValue;
            var isUpcoming = !isCompleted && interview.ScheduledAt > now;
            var isPast = !isCompleted && interview.ScheduledAt <= now;

            var viewModel = new InterviewDetailsViewModel
            {
                Id = interview.Id,
                ScheduledAt = interview.ScheduledAt,
                Notes = interview.Notes,
                CompletedAt = interview.CompletedAt,
                IsCompleted = isCompleted,
                IsUpcoming = isUpcoming,
                IsPast = isPast,
                CandidateId = interview.CandidateId,
                CandidateName = interview.CandidateName,
                CandidateEmail = candidateDetails?.Email ?? "",
                CandidatePhone = candidateDetails?.Phone,
                HasCandidateCV = candidateDetails?.HasCV ?? false,
                InterviewerId = interview.InterviewerId,
                InterviewerName = interview.InterviewerName,
                InterviewerEmail = interviewer?.Email ?? "",
                ApplicationId = interview.ApplicationId,
                JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A",
                ApplicationStatus = applicationDetails?.Status switch
                {
                    HireMe.DomainModel.Enums.ApplicationStatus.Applied => "Подаден",
                    HireMe.DomainModel.Enums.ApplicationStatus.Screening => "Проверка",
                    HireMe.DomainModel.Enums.ApplicationStatus.Interview => "Интервю",
                    HireMe.DomainModel.Enums.ApplicationStatus.TechnicalTest => "Технически тест",
                    HireMe.DomainModel.Enums.ApplicationStatus.Offer => "Оферта предложена",
                    HireMe.DomainModel.Enums.ApplicationStatus.Hired => "Нает",
                    HireMe.DomainModel.Enums.ApplicationStatus.Rejected => "Неодобрен",
                    _ => applicationDetails?.Status.ToString() ?? "Неизвестен"
                },
                CanEdit = !isCompleted,
                CanComplete = !isCompleted && isPast,
                CanDelete = !isCompleted
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading interview details for ID {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на детайлите на интервюто.";
            return RedirectToAction(nameof(Index));
        }
    }

    // GET: /Interviews/Create?applicationId=5
    [HttpGet]
    [Authorize(Roles = "HR,Admin,RecruiterAssistant")]
    public IActionResult Create(int? applicationId)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за насрочване на интервю.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new CreateInterviewViewModel();

            if (applicationId.HasValue)
            {
                // Pre-fill with application details
                var application = GetApplication(applicationId.Value);
                if (application is not null)
                {
                    var existingInterview = _interviewService.GetAll(new BaseFilter<InterviewFilter>
                    {
                        Filter = new InterviewFilter { ApplicationId = applicationId.Value }
                    })
                        .OrderByDescending(i => i.ScheduledAt)
                        .FirstOrDefault();

                    if (existingInterview is not null)
                    {
                        TempData["InfoMessage"] = "За тази кандидатура вече има интервю. Можете да го редактирате.";
                        return RedirectToAction(nameof(Edit), new { id = existingInterview.Id });
                    }

                    viewModel.ApplicationId = applicationId.Value;
                    viewModel.CandidateName = application.CandidateName;
                    viewModel.JobPositionTitle = application.JobPositionTitle;
                }
            }
            else
            {
                // Get available applications for dropdown
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                var applications = _applicationService.GetAll(new BaseFilter<ApplicationFilter>());

                // For HR, filter by their positions
                if ((User.IsInRole("HR") && (!User.IsInRole("Admin") && !User.IsInRole("RecruiterAssistant"))))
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

                var applicationIdsWithInterview = _interviewService.GetAll(new BaseFilter<InterviewFilter>())
                    .Select(i => i.ApplicationId)
                    .Distinct()
                    .ToList();

                applications = applications.Where(a => !applicationIdsWithInterview.Contains(a.Id));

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
            _logger.LogError(ex, "Error loading create interview page");
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Interviews/Create
    [HttpPost]
    [Authorize(Roles = "HR,Admin,RecruiterAssistant")]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CreateInterviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            // Verify access to application
            var application = GetApplication(model.ApplicationId);
            if (application is null)
            {
                TempData["ErrorMessage"] = "Кандидатурата не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            var existingInterview = _interviewService.GetAll(new BaseFilter<InterviewFilter>
            {
                Filter = new InterviewFilter { ApplicationId = model.ApplicationId }
            })
                .OrderByDescending(i => i.ScheduledAt)
                .FirstOrDefault();

            if (existingInterview is not null)
            {
                TempData["ErrorMessage"] = "За тази кандидатура вече има насрочено интервю. Можете само да го редактирате.";
                return RedirectToAction(nameof(Edit), new { id = existingInterview.Id });
            }

            // For HR, verify they own the position
            if ((User.IsInRole("HR") && (!User.IsInRole("Admin") && !User.IsInRole("RecruiterAssistant"))))
            {
                var jobPosition = GetJobPosition(application.JobPositionId);
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате права да насрочвате интервюта за тази кандидатура.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Validate scheduled time is in the future
            if (model.ScheduledAt <= DateTime.Now)
            {
                ModelState.AddModelError("ScheduledAt", "Интервюто трябва да бъде насрочено за бъдеща дата и час.");
                return View(model);
            }

            var dto = new CreateInterviewRequest
            {
                ApplicationId = model.ApplicationId,
                InterviewerId = currentUserId, // Always set to current user
                ScheduledAt = model.ScheduledAt,
                Notes = model.Notes
            };

            var interviewId = _interviewService.Add(dto);
            
            _logger.LogInformation("Interview {InterviewId} created for application {ApplicationId}", 
                interviewId, model.ApplicationId);
            // Generate notification (would be delivered to candidate in a full persistent notification system)
            var interviewNotification = _notificationService.CreateInterviewScheduledNotification(
                interviewId, model.ScheduledAt, application.JobPositionTitle ?? "the position");

            try
            {
                var hubContext = HttpContext.RequestServices.GetService<IHubContext<NotificationHub>>();
                if (hubContext is not null)
                {
                    hubContext.Clients.User(application.CandidateUserId.ToString())
                        .SendAsync("ReceiveInterviewScheduledNotification", new
                        {
                            RecipientUserId = application.CandidateUserId,
                            interviewNotification.Type,
                            interviewNotification.Title,
                            interviewNotification.Message,
                            interviewNotification.Link
                        })
                        .GetAwaiter()
                        .GetResult();
                }
            }
            catch (Exception hubEx)
            {
                _logger.LogWarning(hubEx, "Failed to send SignalR interview notification for InterviewId={InterviewId}", interviewId);
            }

            TempData["SuccessMessage"] = $"Интервюто е насрочено за {model.ScheduledAt:dd MMM yyyy HH:mm}.";
            return RedirectToAction(nameof(Details), new { id = interviewId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating interview for application {ApplicationId}", model.ApplicationId);
            TempData["ErrorMessage"] = "Грешка при насрочване на интервюто.";
            return View(model);
        }
    }

    // GET: /Interviews/Edit/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Edit(int id)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за редактиране на интервю.";
                return RedirectToAction(nameof(Index));
            }

            var interview = GetInterview(id);
            if (interview is null)
            {
                TempData["ErrorMessage"] = "Интервюто не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            if (interview.CompletedAt.HasValue)
            {
                TempData["ErrorMessage"] = "Не може да се редактира завършено интервю.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Check access permissions for HR
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                var application = GetApplication(interview.ApplicationId);
                if (application is null)
                {
                    TempData["ErrorMessage"] = "Свързаната кандидатура не е намерена.";
                    return RedirectToAction(nameof(Index));
                }

                var jobPosition = GetJobPosition(application.JobPositionId);
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате достъп да редактирате това интервю.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Get application details
            var applicationDetails = GetApplication(interview.ApplicationId);

            var viewModel = new EditInterviewViewModel
            {
                Id = interview.Id,
                InterviewerId = interview.InterviewerId,
                InterviewerName = interview.InterviewerName,
                ScheduledAt = interview.ScheduledAt,
                Notes = interview.Notes,
                CandidateName = interview.CandidateName,
                JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A",
                ApplicationId = interview.ApplicationId
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading edit form for interview {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра за редактиране.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Interviews/Edit/5
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(EditInterviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var interview = GetInterview(model.Id);
            if (interview is null)
            {
                TempData["ErrorMessage"] = "Интервюто не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            if (interview.CompletedAt.HasValue)
            {
                TempData["ErrorMessage"] = "Не може да се редактира завършено интервю.";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }

            // For HR, verify access
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                var application = GetApplication(interview.ApplicationId);
                if (application is null)
                {
                    TempData["ErrorMessage"] = "Свързаната кандидатура не е намерена.";
                    return RedirectToAction(nameof(Index));
                }

                var jobPosition = GetJobPosition(application.JobPositionId);
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате права да редактирате това интервю.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Validate scheduled time is in the future
            if (model.ScheduledAt <= DateTime.Now)
            {
                ModelState.AddModelError("ScheduledAt", "Интервюто трябва да бъде насрочено за бъдеща дата и час.");
                return View(model);
            }

            var dto = new UpdateInterviewRequest
            {
                InterviewerId = interview.InterviewerId, // Keep original interviewer
                ScheduledAt = model.ScheduledAt,
                Notes = model.Notes
            };

            var success = _interviewService.Edit(model.Id, dto);

            if (success)
            {
                _logger.LogInformation("Interview {InterviewId} updated", model.Id);
                TempData["SuccessMessage"] = "Интервюто е актуализирано успешно.";
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            else
            {
                TempData["ErrorMessage"] = "Неуспешна актуализация на интервюто.";
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating interview {Id}", model.Id);
            TempData["ErrorMessage"] = "Грешка при актуализиране на интервюто.";
            return View(model);
        }
    }

    // GET: /Interviews/Complete/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Complete(int id)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за приключване на интервю.";
                return RedirectToAction(nameof(Index));
            }

            var interview = GetInterview(id);
            if (interview is null)
            {
                TempData["ErrorMessage"] = "Интервюто не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            if (interview.CompletedAt.HasValue)
            {
                TempData["ErrorMessage"] = "Интервюто вече е завършено.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Check access permissions for HR
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                    return RedirectToAction(nameof(Index));
                }

                var application = GetApplication(interview.ApplicationId);
                if (application is null)
                {
                    TempData["ErrorMessage"] = "Свързаната кандидатура не е намерена.";
                    return RedirectToAction(nameof(Index));
                }

                var jobPosition = GetJobPosition(application.JobPositionId);
                if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
                {
                    TempData["ErrorMessage"] = "Нямате достъп да приключите това интервю.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Get application details
            var applicationDetails = GetApplication(interview.ApplicationId);

            var viewModel = new CompleteInterviewViewModel
            {
                InterviewId = interview.Id,
                Notes = interview.Notes,
                CompletedAt = DateTime.Now,
                CandidateName = interview.CandidateName,
                JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A",
                ScheduledAt = interview.ScheduledAt
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading complete form for interview {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Interviews/Complete/5
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult Complete(CompleteInterviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            var dto = new CompleteInterviewRequest
            {
                Notes = model.Notes,
                CompletedAt = model.CompletedAt
            };

            if (TryCompleteInterview(model.InterviewId, dto, currentUserId, out var errorMessage))
            {
                _logger.LogInformation("Interview {InterviewId} marked as completed", model.InterviewId);
                TempData["SuccessMessage"] = "Интервюто е отбелязано като завършено успешно.";
                return RedirectToAction(nameof(Details), new { id = model.InterviewId });
            }

            TempData["ErrorMessage"] = errorMessage;
            if (errorMessage.Contains("вече е завършено", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction(nameof(Details), new { id = model.InterviewId });
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing interview {Id}", model.InterviewId);
            TempData["ErrorMessage"] = "Грешка при приключване на интервюто.";
            return View(model);
        }
    }

    // POST: /Interviews/Delete/5
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за изтриване на интервю.";
                return RedirectToAction(nameof(Index));
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            if (TryDeleteInterview(id, currentUserId, out var errorMessage))
            {
                _logger.LogInformation("Interview {InterviewId} deleted", id);
                TempData["SuccessMessage"] = "Интервюто е изтрито успешно.";
            }
            else
            {
                TempData["ErrorMessage"] = errorMessage;
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting interview {Id}", id);
            TempData["ErrorMessage"] = "Грешка при изтриване на интервюто.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Interviews/BulkAction
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult BulkAction(int[] selectedInterviewIds, string bulkAction, string? bulkNotes)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Невалидни данни за групова операция върху интервютата.";
                return RedirectToAction(nameof(Index));
            }

            var ids = selectedInterviewIds?.Distinct().ToList() ?? new List<int>();
            if (!ids.Any())
            {
                TempData["ErrorMessage"] = "Моля, изберете поне едно интервю.";
                return RedirectToAction(nameof(Index));
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            var successCount = 0;
            var failedCount = 0;
            var sampleErrors = new List<string>();

            foreach (var interviewId in ids)
            {
                if (bulkAction == "complete")
                {
                    var dto = new CompleteInterviewRequest
                    {
                        Notes = string.IsNullOrWhiteSpace(bulkNotes) ? null : bulkNotes,
                        CompletedAt = DateTime.Now
                    };

                    if (TryCompleteInterview(interviewId, dto, currentUserId, out var errorMessage))
                    {
                        successCount++;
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
                else if (bulkAction == "delete")
                {
                    if (TryDeleteInterview(interviewId, currentUserId, out var errorMessage))
                    {
                        successCount++;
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
            }

            if (successCount > 0)
            {
                TempData["SuccessMessage"] = bulkAction == "complete"
                    ? $"Приключени са {successCount} интервют{(successCount == 1 ? "о" : "а")}."
                    : $"Изтрити са {successCount} интервют{(successCount == 1 ? "о" : "а")}.";
            }

            if (failedCount > 0)
            {
                var details = sampleErrors.Any() ? $" Примери: {string.Join(" ", sampleErrors)}" : string.Empty;
                TempData["InfoMessage"] = $"Пропуснати са {failedCount} интервют{(failedCount == 1 ? "о" : "а")}.{details}";
            }

            if (successCount == 0 && failedCount > 0)
            {
                TempData["ErrorMessage"] = sampleErrors.FirstOrDefault() ?? "Неуспешна групова операция върху интервютата.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk processing interviews");
            TempData["ErrorMessage"] = "Грешка при групово обработване на интервютата.";
            return RedirectToAction(nameof(Index));
        }
    }

}
