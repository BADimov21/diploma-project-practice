using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.Filters;
using HireMe.DomainModel.Enums;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Extensions;
using HireMe.Web.Hubs;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using System.Globalization;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing job positions and job applications.
/// Handles job posting CRUD operations, required skills, and candidate applications.
/// </summary>
[Authorize]
public partial class JobPositionsController : Controller
{
    private readonly IJobPositionService _jobPositionService;
    private readonly ISkillService _skillService;
    private readonly ICandidateService _candidateService;
    private readonly IApplicationService _applicationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationService _notificationService;
    private readonly IRankingService _rankingService;
    private readonly ILogger<JobPositionsController> _logger;

    public JobPositionsController(
        IJobPositionService jobPositionService,
        ISkillService skillService,
        ICandidateService candidateService,
        IApplicationService applicationService,
        ICurrentUserService currentUserService,
        INotificationService notificationService,
        IRankingService rankingService,
        ILogger<JobPositionsController> logger)
    {
        _jobPositionService = jobPositionService;
        _skillService = skillService;
        _candidateService = candidateService;
        _applicationService = applicationService;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
        _rankingService = rankingService;
        _logger = logger;
    }

    // GET: /JobPositions
    [HttpGet]
    public IActionResult Index(JobPositionFilterViewModel filters, int page = 1, int pageSize = 10)
    {
        var skills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();

        var baseFilter = new BaseFilter<JobPositionFilter>
        {
            Page = page,
            PageSize = pageSize,
            FreeTextSearch = filters.SearchTerm,
            Filter = new JobPositionFilter
            {
                IsOpen = filters.IsOpen,
                CreatedByName = filters.CreatedByName,
                CreatedAfter = filters.CreatedAfter,
                CreatedBefore = filters.CreatedBefore,
                RequiredSkillIds = filters.RequiredSkillIds
            }
        };

        var jobPositions = _jobPositionService.GetAll(baseFilter).ToList();
        var totalCount = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter> 
        { 
            FreeTextSearch = filters.SearchTerm, 
            Filter = baseFilter.Filter 
        }).Count();

        var viewModel = new JobPositionIndexViewModel
        {
            JobPositions = jobPositions.Select(jp => new JobPositionListItemViewModel
            {
                Id = jp.Id,
                Title = jp.Title,
                Description = jp.Description,
                CreatedBy = jp.CreatedBy,
                CreatedByName = jp.CreatedByName,
                CreatedAt = jp.CreatedAt,
                ClosedAt = jp.ClosedAt,
                IsOpen = jp.IsOpen,
                RequiredSkillsCount = jp.RequiredSkills?.Count ?? 0,
                SkillNames = jp.RequiredSkills?.Select(s => s.SkillName).ToList() ?? new()
            }).ToList(),
            Filters = filters,
            AvailableSkills = skills.Select(s => new SkillSelectionViewModel
            {
                Id = s.Id,
                Name = s.Name,
                IsSelected = filters.RequiredSkillIds?.Contains(s.Id) ?? false
            }).ToList(),
            Pagination = new PaginationViewModel
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalCount
            }
        };

        return View(viewModel);
    }

    // GET: /JobPositions/Details/5
    [HttpGet]
    public IActionResult Details(int id, int rankingPage = 1, int rankingPageSize = 10)
    {
        var jobPosition = GetJobPosition(id);
        
        if (jobPosition is null)
        {
            TempData["ErrorMessage"] = "Позицията не е намерена.";
            return RedirectToAction(nameof(Index));
        }

        // Check if current user has already applied (for Candidate role)
        bool hasApplied = false;
        if (User.IsInRole("Candidate"))
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userIdClaim) && int.TryParse(userIdClaim, out int currentUserId))
            {
                var candidate = _candidateService.GetAll(new BaseFilter<CandidateFilter>())
                    .FirstOrDefault(c => c.UserId == currentUserId);
                
                if (candidate is not null)
                {
                    var existingApplication = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
                    {
                        Filter = new ApplicationFilter
                        {
                            CandidateId = candidate.Id,
                            JobPositionId = id
                        }
                    }).FirstOrDefault();
                    
                    hasApplied = existingApplication is not null;
                }
            }
        }

        var viewModel = new JobPositionDetailsViewModel
        {
            Id = jobPosition.Id,
            Title = jobPosition.Title,
            Description = jobPosition.Description,
            CreatedBy = jobPosition.CreatedBy,
            CreatedByName = jobPosition.CreatedByName,
            CreatedAt = jobPosition.CreatedAt,
            ClosedAt = jobPosition.ClosedAt,
            IsOpen = jobPosition.IsOpen,
            RequiredSkills = jobPosition.RequiredSkills?.Select(s => new JobPositionSkillViewModel
            {
                SkillId = s.SkillId,
                SkillName = s.SkillName,
                IsRequired = s.IsRequired,
                Weight = s.Weight
            }).ToList() ?? new(),
            HasApplied = hasApplied
        };

        // Always load real application count independently from ranking.
        viewModel.ApplicationCount = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
        {
            Filter = new ApplicationFilter
            {
                JobPositionId = id
            }
        }).Count();

        // Load ranking for HR/Admin users
        if (User.IsInRole("HR") || User.IsInRole("Admin"))
        {
            try
            {
                var rankedQuery = _rankingService.RankCandidatesForPosition(id);
                
                // Get total count before pagination
                viewModel.RankingTotalCount = rankedQuery.Count();
                
                // Apply pagination
                viewModel.RankingPage = rankingPage;
                viewModel.RankingPageSize = rankingPageSize;
                
                viewModel.RankedCandidates = rankedQuery
                    .Skip((rankingPage - 1) * rankingPageSize)
                    .Take(rankingPageSize)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load ranking for position {Id}", id);
                viewModel.RankedCandidates = new();
                viewModel.RankingLoadFailed = true;
            }
        }

        return View(viewModel);
    }

    // GET: /JobPositions/Create
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Create()
    {
        try
        {
            var skills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
            
            _logger.LogInformation("JobPositions/Create GET - Loaded {SkillCount} skills", skills.Count);
            
            var viewModel = new CreateJobPositionViewModel
            {
                AvailableSkills = skills.Select(s => new SkillSelectionViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    IsSelected = false
                }).ToList()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading Create job position page");
            TempData["ErrorMessage"] = "Грешка при зареждане на страницата. Моля, опитайте отново.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /JobPositions/Create
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateJobPositionViewModel model, List<int>? selectedSkillIds, List<string>? skillNames, List<bool>? isRequired, List<string>? weights)
    {
        ViewBag.SelectedSkillIds = selectedSkillIds ?? new List<int>();
        ViewBag.SkillNames = skillNames ?? new List<string>();

        if (!ModelState.IsValid)
        {
            var skills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
            model.AvailableSkills = skills.Select(s => new SkillSelectionViewModel
            {
                Id = s.Id,
                Name = s.Name,
                IsSelected = selectedSkillIds?.Contains(s.Id) ?? false
            }).ToList();
            
            return View(model);
        }

        try
        {
            var user = await _currentUserService.GetUserAsync();
            if (user is null)
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            var requiredSkills = new List<JobPositionSkillRequest>();
            if (skillNames is not null && skillNames.Any())
            {
                for (int i = 0; i < skillNames.Count; i++)
                {
                    try
                    {
                        // Get or create skill (LinkedIn-style)
                        int skillId;
                        if (selectedSkillIds is not null && i < selectedSkillIds.Count && selectedSkillIds[i] > 0)
                        {
                            skillId = selectedSkillIds[i];
                        }
                        else
                        {
                            // Auto-create new skill (thread-safe with race condition handling)
                            skillId = _skillService.GetOrCreate(skillNames[i]);
                            _logger.LogInformation("Auto-created skill '{SkillName}' with ID {SkillId}", skillNames[i], skillId);
                        }

                        requiredSkills.Add(new JobPositionSkillRequest
                        {
                            SkillId = skillId,
                            IsRequired = isRequired?[i] ?? true,
                            Weight = ParseWeight(weights, i)
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing skill '{SkillName}'", skillNames[i]);
                        throw new InvalidOperationException($"Failed to process skill '{skillNames[i]}'. Please try again.", ex);
                    }
                }
            }

            var createRequest = new CreateJobPositionRequest
            {
                Title = model.Title,
                Description = model.Description,
                RequiredSkills = requiredSkills.Any() ? requiredSkills : null
            };

            var jobPositionId = _jobPositionService.Add(createRequest);

            return RedirectToAction(nameof(Details), new { id = jobPositionId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating job position");
            TempData["ErrorMessage"] = "Грешка при създаване на позицията.";
            
            var skills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
            model.AvailableSkills = skills.Select(s => new SkillSelectionViewModel
            {
                Id = s.Id,
                Name = s.Name,
                IsSelected = selectedSkillIds?.Contains(s.Id) ?? false
            }).ToList();
            
            return View(model);
        }
    }


    // GET: /JobPositions/Edit/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Edit(int id)
    {
        var jobPosition = GetJobPosition(id);
        
        if (jobPosition is null)
        {
            TempData["ErrorMessage"] = "Позицията не е намерена.";
            return RedirectToAction(nameof(Index));
        }

        // Only the creator or Admin can edit the job position
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да редактирате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var viewModel = new EditJobPositionViewModel
        {
            Id = jobPosition.Id,
            Title = jobPosition.Title,
            Description = jobPosition.Description,
            IsOpen = jobPosition.IsOpen,
            CurrentTitle = jobPosition.Title,
            CurrentIsOpen = jobPosition.IsOpen
        };

        return View(viewModel);
    }

    // POST: /JobPositions/Edit/5
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, EditJobPositionViewModel model)
    {
        // Only the creator or Admin can edit the job position
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да редактирате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var updateRequest = new UpdateJobPositionRequest
            {
                Title = model.Title,
                Description = model.Description,
                IsOpen = model.IsOpen
            };

            var success = _jobPositionService.Edit(id, updateRequest);

            if (!success)
            {
                TempData["ErrorMessage"] = "Позицията не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Позицията е актуализирана успешно.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating job position {Id}", id);
            TempData["ErrorMessage"] = "Грешка при актуализиране на позицията.";
            return View(model);
        }
    }

    // GET: /JobPositions/Archive/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Archive(int id)
    {
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да архивирате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Index));
        }

        var jobPosition = GetJobPosition(id);
        
        if (jobPosition is null)
        {
            TempData["ErrorMessage"] = "Позицията не е намерена.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new JobPositionDetailsViewModel
        {
            Id = jobPosition.Id,
            Title = jobPosition.Title,
            Description = jobPosition.Description,
            CreatedByName = jobPosition.CreatedByName,
            CreatedAt = jobPosition.CreatedAt,
            IsOpen = jobPosition.IsOpen
        };

        return View(viewModel);
    }

    // POST: /JobPositions/Archive/5
    [HttpPost, ActionName("Archive")]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult ArchiveConfirmed(int id)
    {
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да архивирате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var archiveRequest = new ArchiveJobPositionRequest
            {
                ClosedAt = DateTime.Now
            };

            var success = _jobPositionService.Archive(id, archiveRequest);

            if (!success)
            {
                TempData["ErrorMessage"] = "Позицията не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Позицията е архивирана успешно.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error archiving job position {Id}", id);
            TempData["ErrorMessage"] = "Грешка при архивиране на позицията.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // GET: /JobPositions/Delete/5
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Delete(int id)
    {
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да изтривате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Index));
        }
        
        var jobPosition = GetJobPosition(id);
        
        if (jobPosition is null)
        {
            TempData["ErrorMessage"] = "Позицията не е намерена.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new JobPositionDetailsViewModel
        {
            Id = jobPosition.Id,
            Title = jobPosition.Title,
            Description = jobPosition.Description,
            CreatedByName = jobPosition.CreatedByName,
            CreatedAt = jobPosition.CreatedAt,
            IsOpen = jobPosition.IsOpen
        };

        return View(viewModel);
    }

    // POST: /JobPositions/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!User.IsInRole("Admin") && !IsJobPositionCreator(id))
        {
            TempData["ErrorMessage"] = "Можете да изтривате само позиции, създадени от вас.";
            return RedirectToAction(nameof(Index));
        }
        
        try
        {
            var success = _jobPositionService.Delete(id);

            if (!success)
            {
                TempData["ErrorMessage"] = "Позицията не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Позицията и всички свързани данни са изтрити успешно.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting job position {Id}", id);
            TempData["ErrorMessage"] = $"Грешка при изтриване на позицията: {ex.Message}";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // GET: /JobPositions/Apply/5
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult Apply(int id)
    {
        try
        {
            // Get job position
            var jobPosition = GetJobPosition(id);
            if (jobPosition is null)
            {
                TempData["ErrorMessage"] = "Позицията не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            if (!jobPosition.IsOpen)
            {
                TempData["ErrorMessage"] = "Тази позиция вече не приема кандидатури.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            // Check if user already has a candidate profile
            var existingCandidate = _candidateService.GetAll(new BaseFilter<CandidateFilter>())
                .FirstOrDefault(c => c.UserId == currentUserId);

            // Check if already applied
            if (existingCandidate is not null)
            {
                var existingApplication = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
                {
                    Filter = new ApplicationFilter
                    {
                        CandidateId = existingCandidate.Id,
                        JobPositionId = id
                    }
                }).FirstOrDefault();

                if (existingApplication is not null)
                {
                    TempData["ErrorMessage"] = "Вече сте кандидатствали за тази позиция.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var viewModel = new JobPositionApplyViewModel
            {
                JobPositionId = jobPosition.Id,
                JobPositionTitle = jobPosition.Title,
                JobPositionDescription = jobPosition.Description,
                RequiredSkills = jobPosition.RequiredSkills?.Select(s => s.SkillName).ToList() ?? new(),
                ExistingCandidateId = existingCandidate?.Id,
                HasExistingCV = existingCandidate?.HasCV ?? false,
                HasCandidateProfile = existingCandidate is not null,
                Source = ApplicationSource.CompanyWebsite,
                RelevantExperienceYears = 0
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading apply page for job position {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на формуляра за кандидатстване.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // POST: /JobPositions/Apply/5
    [HttpPost]
    [Authorize(Roles = "Candidate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(JobPositionApplyViewModel model)
    {
        // Log incoming values FIRST for debugging
        _logger.LogInformation("Apply POST called - JobPositionId: {JobPositionId}, HasExistingCV: {HasExistingCV}, ExistingCandidateId: {ExistingCandidateId}, CVFile: {CVFile}", 
            model.JobPositionId, model.HasExistingCV, model.ExistingCandidateId, model.CVFile?.FileName ?? "null");
        
        // Log ALL ModelState errors BEFORE removing any
        if (!ModelState.IsValid)
        {
            foreach (var key in ModelState.Keys)
            {
                var errors = ModelState[key]?.Errors;
                if (errors is not null && errors.Count > 0)
                {
                    _logger.LogWarning("BEFORE REMOVE - ModelState error for field '{Field}': {Errors}", 
                        key, string.Join(", ", errors.Select(e => e.ErrorMessage)));
                }
            }
        }
        
        // Remove ModelState errors for display-only fields that are not bound from form
        ModelState.Remove("JobPositionTitle");
        ModelState.Remove("JobPositionDescription");
        ModelState.Remove("RequiredSkills");
        ModelState.Remove("HasCandidateProfile");
        
        // Log ModelState errors AFTER removing display fields
        if (!ModelState.IsValid)
        {
            foreach (var key in ModelState.Keys)
            {
                var errors = ModelState[key]?.Errors;
                if (errors is not null && errors.Count > 0)
                {
                    _logger.LogWarning("AFTER REMOVE - ModelState error for field '{Field}': {Errors}", 
                        key, string.Join(", ", errors.Select(e => e.ErrorMessage)));
                }
            }
        }
        
        // Validate PDF file
        if (model.CVFile is not null)
        {
            // Check file extension
            var extension = Path.GetExtension(model.CVFile.FileName).ToLowerInvariant();
            if (extension != ".pdf")
            {
                ModelState.AddModelError("CVFile", "Разрешени са само PDF файлове.");
            }

            // Check file size (max 5MB)
            if (model.CVFile.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("CVFile", "Размерът на файла не може да надвишава 5 MB.");
            }
        }
        else if (!model.HasExistingCV)
        {
            // No file uploaded and no existing CV
            ModelState.AddModelError("CVFile", "Моля, качете автобиографията си във формат PDF.");
        }

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Validation failed. Returning to view.");
            // Reload job position details for display
            PopulateApplyModelFromJobPosition(model);
            return View(model);
        }

        try
        {
            // Get job position
            var jobPosition = GetJobPosition(model.JobPositionId);
            if (jobPosition is null)
            {
                TempData["ErrorMessage"] = "Позицията не е намерена.";
                return RedirectToAction(nameof(Index));
            }

            if (!jobPosition.IsOpen)
            {
                TempData["ErrorMessage"] = "Тази позиция вече не приема кандидатури.";
                return RedirectToAction(nameof(Details), new { id = model.JobPositionId });
            }

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction(nameof(Index));
            }

            // Handle file upload - read into memory for database storage
            byte[]? cvData = null;
            string? cvFileName = null;
            string? cvContentType = null;
            
            if (model.CVFile is not null)
            {
                try
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await model.CVFile.CopyToAsync(memoryStream);
                        cvData = memoryStream.ToArray();
                    }
                    
                    cvFileName = model.CVFile.FileName;
                    cvContentType = model.CVFile.ContentType;
                    
                    _logger.LogInformation("CV file read successfully for user {UserId}: {FileName} ({Size} bytes)", 
                        currentUserId, cvFileName, cvData.Length);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reading CV file for user {UserId}", currentUserId);
                    ModelState.AddModelError("CVFile", "Възникна грешка при прочитането на CV файла. Моля, опитайте отново.");
                    
                    PopulateApplyModelFromJobPosition(model);
                    return View(model);
                }
            }

            // Get or create candidate profile
            var candidate = _candidateService.GetAll(new BaseFilter<CandidateFilter>())
                .FirstOrDefault(c => c.UserId == currentUserId);

            int candidateId;
            if (candidate is null)
            {
                // Create candidate profile automatically
                var createCandidateDto = new CreateCandidateRequest
                {
                    UserId = currentUserId,
                    CVData = cvData,
                    CVFileName = cvFileName,
                    CVContentType = cvContentType,
                    Notes = null
                };
                candidateId = _candidateService.Add(createCandidateDto);
                _logger.LogInformation("Auto-created candidate profile for user {UserId}", currentUserId);
            }
            else
            {
                candidateId = candidate.Id;
                
                // Update CV if new file uploaded
                if (cvData is not null)
                {
                    var updateDto = new UpdateCandidateRequest
                    {
                        CVData = cvData,
                        CVFileName = cvFileName,
                        CVContentType = cvContentType,
                        Notes = candidate.Notes
                    };
                    _candidateService.Edit(candidateId, updateDto);
                }
            }

            // Check if already applied (double-check)
            var existingApplication = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
            {
                Filter = new ApplicationFilter
                {
                    CandidateId = candidateId,
                    JobPositionId = model.JobPositionId
                }
            }).FirstOrDefault();

            if (existingApplication is not null)
            {
                TempData["ErrorMessage"] = "Вече сте кандидатствали за тази позиция.";
                return RedirectToAction(nameof(Details), new { id = model.JobPositionId });
            }

            // Create application - EducationLevel is fetched from candidate profile, not from form
            var createApplicationDto = new CreateApplicationRequest
            {
                CandidateId = candidateId,
                JobPositionId = model.JobPositionId,
                Source = model.Source.HasValue ? model.Source.Value.GetDisplayName() : string.Empty,
                EducationLevel = null, // Will be populated from candidate's education profile
                RelevantExperienceYears = model.RelevantExperienceYears ?? 0
            };

            var applicationId = _applicationService.Add(createApplicationDto);
            var notification = _notificationService.CreateNewApplicationNotification(
                applicationId, User.Identity?.Name ?? "A candidate", jobPosition.Title);

            // Deliver real-time notification only to the user who created the job position.
            try
            {
                var hubContext = HttpContext.RequestServices.GetService<IHubContext<NotificationHub>>();
                if (hubContext is not null)
                {
                    await hubContext.Clients.User(jobPosition.CreatedBy.ToString())
                        .SendAsync("ReceiveNewApplicationNotification", new
                        {
                            RecipientUserId = jobPosition.CreatedBy,
                            notification.Type,
                            notification.Title,
                            notification.Message,
                            notification.Link
                        });
                }
            }
            catch (Exception hubEx)
            {
                _logger.LogWarning(hubEx, "Failed to publish SignalR notification for application {ApplicationId}", applicationId);
            }

            TempData["SuccessMessage"] = "Вашата кандидатура е изпратена успешно!";
            _logger.LogInformation("Application {ApplicationId} created for candidate {CandidateId} and job position {JobPositionId}", 
                applicationId, candidateId, model.JobPositionId);
            
            // Redirect to My Applications so candidate can see their submission
            return RedirectToAction("Index", "Applications");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting application for job position {JobPositionId}", model.JobPositionId);
            ModelState.AddModelError("", "Възникна грешка при изпращането на кандидатурата. Моля, опитайте отново.");
            
            // Reload job position details
            PopulateApplyModelFromJobPosition(model);
            
            return View(model);
        }
    }

}
