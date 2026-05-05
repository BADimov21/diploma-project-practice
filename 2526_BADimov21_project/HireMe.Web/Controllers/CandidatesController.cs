using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Models.ViewModels;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.Filters;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;
using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.Web.Extensions;
using System.Security.Claims;
using System.IO.Compression;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing candidate profiles, skills, and education.
/// Provides CRUD operations for candidates and their associated data.
/// </summary>
[Authorize]
public partial class CandidatesController : Controller
{
    private readonly ICandidateService _candidateService;
    private readonly ISkillService _skillService;
    private readonly IApplicationService _applicationService;
    private readonly IInterviewService _interviewService;
    private readonly IJobPositionService _jobPositionService;
    private readonly ILogger<CandidatesController> _logger;

    public CandidatesController(
        ICandidateService candidateService,
        ISkillService skillService,
        IApplicationService applicationService,
        IInterviewService interviewService,
        IJobPositionService jobPositionService,
        ILogger<CandidatesController> logger)
    {
        _candidateService = candidateService;
        _skillService = skillService;
        _applicationService = applicationService;
        _interviewService = interviewService;
        _jobPositionService = jobPositionService;
        _logger = logger;
    }

    // GET: Candidates
    // HR users see only candidates who applied to their job positions
    // Admin users see all candidates
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Index(CandidateFilterViewModel? filters, int page = 1)
    {
        try
        {
            filters ??= new CandidateFilterViewModel();
            filters.CurrentPage = page;

            // Get current user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                ViewBag.TotalCount = 0;
                ViewBag.TotalPages = 0;
                ViewBag.CurrentPage = 1;
                ViewBag.Filters = filters ?? new CandidateFilterViewModel();
                ViewBag.AvailableSkills = new SelectList(Enumerable.Empty<object>());
                return View(new List<CandidateIndexViewModel>());
            }

            // Get candidate IDs based on role
            List<int>? allowedCandidateIds;
            
            if (User.IsInRole("Admin"))
            {
                // Admin sees all candidates
                allowedCandidateIds = null; // null means no restriction
            }
            else if (User.IsInRole("HR"))
            {
                // HR sees only candidates who applied to their positions
                var hrJobPositions = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
                {
                    Filter = new JobPositionFilter { CreatedBy = currentUserId }
                }).Select(jp => jp.Id).ToList();

                if (!hrJobPositions.Any())
                {
                    // HR has no job positions, so no candidates to show
                    ViewBag.Filters = filters;
                    ViewBag.TotalCount = 0;
                    ViewBag.TotalPages = 0;
                    ViewBag.CurrentPage = filters.CurrentPage;
                    ViewBag.AvailableSkills = new SelectList(Enumerable.Empty<object>());
                    return View(new List<CandidateIndexViewModel>());
                }

                // Get all applications for HR's job positions
                var applications = _applicationService.GetAll(new BaseFilter<ApplicationFilter>())
                    .Where(a => hrJobPositions.Contains(a.JobPositionId))
                    .ToList();

                allowedCandidateIds = applications.Select(a => a.CandidateId).Distinct().ToList();
                
                if (!allowedCandidateIds.Any())
                {
                    // No applications yet
                    ViewBag.Filters = filters;
                    ViewBag.TotalCount = 0;
                    ViewBag.TotalPages = 0;
                    ViewBag.CurrentPage = filters.CurrentPage;
                    ViewBag.AvailableSkills = new SelectList(Enumerable.Empty<object>());
                    return View(new List<CandidateIndexViewModel>());
                }
            }
            else
            {
                // Should not happen due to authorization, but handle it
                TempData["ErrorMessage"] = "Неоторизиран достъп.";
                ViewBag.TotalCount = 0;
                ViewBag.TotalPages = 0;
                ViewBag.CurrentPage = 1;
                ViewBag.Filters = filters;
                ViewBag.AvailableSkills = new SelectList(Enumerable.Empty<object>());
                return View(new List<CandidateIndexViewModel>());
            }

            // Build filter
            var baseFilter = new BaseFilter<CandidateFilter>
            {
                Filter = new CandidateFilter
                {
                    Email = filters.Email,
                    Phone = filters.Phone,
                    MinYearsOfExperience = filters.MinYearsOfExperience,
                    MaxYearsOfExperience = filters.MaxYearsOfExperience,
                    Education = filters.Education,
                    EducationDegree = filters.EducationDegree,
                    CreatedAfter = filters.CreatedAfter,
                    CreatedBefore = filters.CreatedBefore,
                    MinWorkExperienceYears = filters.MinWorkExperienceYears,
                    MaxWorkExperienceYears = filters.MaxWorkExperienceYears,
                    HasSpecialtyExperience = filters.HasSpecialtyExperience
                },
                FreeTextSearch = filters.SearchTerm,
                Page = filters.CurrentPage,
                PageSize = filters.PageSize
            };

            var candidatesQuery = _candidateService.GetAll(baseFilter);
            
            // Apply role-based filtering
            if (allowedCandidateIds is not null)
            {
                candidatesQuery = candidatesQuery.Where(c => allowedCandidateIds.Contains(c.Id));
            }

            // Apply sorting from UI filter
            candidatesQuery = filters.SortBy switch
            {
                "name" => candidatesQuery.OrderBy(c => c.FullName),
                "email" => candidatesQuery.OrderBy(c => c.Email),
                "created" => candidatesQuery.OrderByDescending(c => c.CreatedAt),
                _ => candidatesQuery.OrderByDescending(c => c.CreatedAt)
            };

            var totalCount = candidatesQuery.Count();
            var candidates = candidatesQuery.ToList();

            var viewModels = candidates.Select(c => new CandidateIndexViewModel
            {
                Id = c.Id,
                FullName = c.FullName,
                Email = c.Email,
                Phone = c.Phone,
                SkillCount = c.Skills?.Count ?? 0,
                EducationCount = c.Educations?.Count ?? 0,
                CreatedAt = c.CreatedAt,
                HasCV = c.HasCV
            }).ToList();

            ViewBag.Filters = filters;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)filters.PageSize);
            ViewBag.CurrentPage = filters.CurrentPage;

            // Load skills for filter dropdown
            var allSkills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
            ViewBag.AvailableSkills = new SelectList(allSkills, "Id", "Name");

            return View(viewModels);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading candidates list");
            TempData["ErrorMessage"] = "Грешка при зареждане на кандидатите.";
            ViewBag.TotalCount = 0;
            ViewBag.TotalPages = 0;
            ViewBag.CurrentPage = 1;
            ViewBag.Filters = filters ?? new CandidateFilterViewModel();
            ViewBag.AvailableSkills = new SelectList(Enumerable.Empty<object>());
            return View(new List<CandidateIndexViewModel>());
        }
    }


    // GET: Candidates/MyProfile
    // Redirects candidate to their own profile edit page
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult MyProfile()
    {
        try
        {
            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserIdClaim) || !int.TryParse(currentUserIdClaim, out int currentUserId))
            {
                TempData["ErrorMessage"] = "Не може да се идентифицира потребителят.";
                return RedirectToAction("Index", "Home");
            }

            var candidate = _candidateService.GetAll(new BaseFilter<CandidateFilter>())
                .FirstOrDefault(c => c.UserId == currentUserId);

            if (candidate is null)
            {
                TempData["ErrorMessage"] = "Профилът на кандидата не е намерен. Моля, кандидатствайте за позиция първо.";
                return RedirectToAction("Index", "JobPositions");
            }

            return RedirectToAction(nameof(Edit), new { id = candidate.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing candidate profile");
            TempData["ErrorMessage"] = "Грешка при достъп до вашия профил.";
            return RedirectToAction("Index", "Home");
        }
    }

    // GET: Candidates/Details/5
    [HttpGet]
    public IActionResult Details(int id)
    {
        try
        {
            var candidate = GetCandidate(id);
            if (candidate is null)
            {
                TempData["ErrorMessage"] = "Кандидатът не е намерен.";
                return RedirectToAction("Index", "Home");
            }

            // Check authorization: HR/Admin can view all, Candidate can only view own profile
            if (User.IsInRole("Candidate") && !IsProfileOwner(id))
            {
                TempData["ErrorMessage"] = "Можете да преглеждате само собствения си профил.";
                return RedirectToAction("Index", "Home");
            }

            // Get application and interview counts
            var applicationCount = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
            {
                Filter = new ApplicationFilter { CandidateId = id }
            }).Count();

            var interviewCount = _interviewService.GetAll(new BaseFilter<InterviewFilter>
            {
                Filter = new InterviewFilter { CandidateId = id }
            }).Count();

            var viewModel = new CandidateDetailsViewModel
            {
                Id = candidate.Id,
                UserId = candidate.UserId,
                FullName = candidate.FullName,
                Email = candidate.Email,
                Phone = candidate.Phone,
                HasCV = candidate.HasCV,
                Notes = candidate.Notes,
                CreatedAt = candidate.CreatedAt,
                Skills = candidate.Skills?.Select(s => new CandidateSkillViewModel
                {
                    SkillId = s.SkillId,
                    SkillName = s.SkillName,
                    StartedSkillAt = s.StartedSkillAt,
                    YearsOfExperience = s.YearsOfExperience
                }).ToList() ?? new List<CandidateSkillViewModel>(),
                Educations = candidate.Educations?.Select(e => new CandidateEducationViewModel
                {
                    Id = e.Id,
                    CandidateId = e.CandidateId,
                    Institution = e.Institution,
                    Degree = e.Degree.TryParseByDisplayName<EducationDegree>(out var parsedDegree) ? parsedDegree : null,
                    FieldOfStudy = e.FieldOfStudy,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    IsCurrentlyEnrolled = e.IsCurrentlyEnrolled,
                    Description = e.Description
                }).ToList() ?? new List<CandidateEducationViewModel>(),
                ApplicationCount = applicationCount,
                InterviewCount = interviewCount
            };

            ViewBag.IsOwner = IsProfileOwner(id);
            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading candidate details for ID: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на детайлите на кандидата.";
            return RedirectToAction(nameof(Index));
        }
    }

    // Note: Candidates are created automatically when users apply to job positions
    // HR cannot manually create candidates

    // GET: Candidates/Edit/5
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult Edit(int id)
    {
        try
        {
            var candidate = GetCandidate(id);
            if (candidate is null)
            {
                TempData["ErrorMessage"] = "Кандидатът не е намерен.";
                return RedirectToAction("Index", "Home");
            }

            // Check if user is the owner of this profile
            if (!IsProfileOwner(id))
            {
                TempData["ErrorMessage"] = "Можете да редактирате само собствения си профил.";
                return RedirectToAction("Index", "Home");
            }

            var viewModel = new CandidateEditViewModel
            {
                Id = candidate.Id,
                Notes = candidate.Notes
            };

            PopulateCandidateEditViewModel(viewModel, candidate);

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading candidate for edit: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на кандидата.";
            return RedirectToAction("Index", "Home");
        }
    }

    // POST: Candidates/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public async Task<IActionResult> Edit(int id, CandidateEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        // Remove validation for Skills (not posted from form)
        ModelState.Remove(nameof(model.Skills));
        // Remove validation for readonly fields
        ModelState.Remove(nameof(model.FullName));
        ModelState.Remove(nameof(model.Email));

        if (!ModelState.IsValid)
        {
            // Reload all candidate data if validation fails
            var candidate = GetCandidate(id);
            if (candidate is not null)
            {
                PopulateCandidateEditViewModel(model, candidate);
            }
            return View(model);
        }

        try
        {
            var dto = new UpdateCandidateRequest
            {
                Notes = model.Notes
            };

            // Handle CV upload if provided
            if (model.CVFile is not null && model.CVFile.Length > 0)
            {
                // Validate file type
                var allowedExtensions = new[] { ".pdf" };
                var extension = Path.GetExtension(model.CVFile.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("CVFile", "Разрешени са само PDF файлове.");
                    // Reload candidate data before returning view
                    var candidateData = GetCandidate(id);
                    if (candidateData is not null)
                    {
                        PopulateCandidateEditViewModel(model, candidateData);
                    }
                    return View(model);
                }

                // Validate file size (5MB max)
                if (model.CVFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("CVFile", "Размерът на файла не може да надвишава 5 MB.");
                    // Reload candidate data before returning view
                    var candidateData = GetCandidate(id);
                    if (candidateData is not null)
                    {
                        PopulateCandidateEditViewModel(model, candidateData);
                    }
                    return View(model);
                }

                // Read file data
                using (var memoryStream = new MemoryStream())
                {
                    await model.CVFile.CopyToAsync(memoryStream);
                    dto.CVData = memoryStream.ToArray();
                    dto.CVFileName = model.CVFile.FileName;
                    dto.CVContentType = model.CVFile.ContentType;
                }
            }

            var result = _candidateService.Edit(id, dto);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешна актуализация на кандидата.";
                // Reload candidate data before returning view
                var candidateData = GetCandidate(id);
                if (candidateData is not null)
                {
                    PopulateCandidateEditViewModel(model, candidateData);
                }
                return View(model);
            }

            TempData["SuccessMessage"] = "Профилът е актуализиран успешно.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating candidate: {Id}", id);
            ModelState.AddModelError("", "Възникна грешка при актуализиране на кандидата.");
            // Reload candidate data before returning view
            var candidateData = GetCandidate(id);
            if (candidateData is not null)
            {
                PopulateCandidateEditViewModel(model, candidateData);
            }
            return View(model);
        }
    }

    // GET: Candidates/Delete/5
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        try
        {
            var candidate = GetCandidate(id);
            if (candidate is null)
            {
                TempData["ErrorMessage"] = "Кандидатът не е намерен.";
                return RedirectToAction(nameof(Index));
            }

            var applicationCount = _applicationService.GetAll(new BaseFilter<ApplicationFilter>
            {
                Filter = new ApplicationFilter { CandidateId = id }
            }).Count();

            var interviewCount = _interviewService.GetAll(new BaseFilter<InterviewFilter>
            {
                Filter = new InterviewFilter { CandidateId = id }
            }).Count();

            var viewModel = new CandidateDeleteViewModel
            {
                Id = candidate.Id,
                FullName = candidate.FullName,
                Email = candidate.Email,
                Phone = candidate.Phone,
                HasCV = candidate.HasCV,
                SkillCount = candidate.Skills?.Count ?? 0,
                EducationCount = candidate.Educations?.Count ?? 0,
                ApplicationCount = applicationCount,
                InterviewCount = interviewCount,
                CreatedAt = candidate.CreatedAt
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading candidate for deletion: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на кандидата.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: Candidates/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            var result = _candidateService.Delete(id);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешно изтриване на кандидата.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            TempData["SuccessMessage"] = "Кандидатът е изтрит успешно.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting candidate: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при изтриване на кандидата.";
            return RedirectToAction(nameof(Delete), new { id });
        }
    }

    // GET: Candidates/AddSkill/5
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult AddSkill(int id)
    {
        var candidate = GetCandidate(id);
        if (candidate is null)
        {
            TempData["ErrorMessage"] = "Кандидатът не е намерен.";
            return RedirectToAction("Index", "Home");
        }

        // Check if user is the owner of this profile
        if (!IsProfileOwner(id))
        {
            TempData["ErrorMessage"] = "Можете да добавяте умения само към собствения си профил.";
            return RedirectToAction("Index", "Home");
        }

        // Load skills for autocomplete suggestions
        var allSkills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
        ViewBag.Skills = allSkills.Select(s => s.Name).ToList();
        PopulateCandidateViewBag(id);

        return View(new AddCandidateSkillViewModel { CandidateId = id });
    }

    // POST: Candidates/AddSkill
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public IActionResult AddSkill(AddCandidateSkillViewModel model)
    {
        // Check if user is the owner of this profile
        if (!IsProfileOwner(model.CandidateId))
        {
            TempData["ErrorMessage"] = "Можете да добавяте умения само към собствения си профил.";
            return RedirectToAction("Index", "Home");
        }

        if (!ModelState.IsValid)
        {
            var allSkills = _skillService.GetAll(new BaseFilter<SkillFilter>()).ToList();
            ViewBag.Skills = allSkills.Select(s => s.Name).ToList();
            PopulateCandidateViewBag(model.CandidateId);
            return View(model);
        }

        try
        {
            // Get or create skill from free-text input (LinkedIn-style)
            var skillId = _skillService.GetOrCreate(model.SkillName);
            _logger.LogInformation("Skill '{SkillName}' resolved to ID {SkillId}", model.SkillName, skillId);

            var dto = new AddCandidateSkillRequest
            {
                SkillId = skillId,
                StartedSkillAt = model.StartedSkillAt
            };

            var result = _candidateService.AddSkill(model.CandidateId, dto);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешно добавяне на умение.";
                return RedirectToAction(nameof(Details), new { id = model.CandidateId });
            }

            TempData["SuccessMessage"] = "Умението е добавено успешно.";
            return RedirectToAction(nameof(Details), new { id = model.CandidateId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding skill to candidate: {CandidateId}", model.CandidateId);
            TempData["ErrorMessage"] = "Грешка при добавяне на умение.";
            return RedirectToAction(nameof(Details), new { id = model.CandidateId });
        }
    }

    // POST: Candidates/DeleteSkill
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public IActionResult DeleteSkill(int candidateId, int skillId)
    {
        // Check if user is the owner of this profile
        if (!IsProfileOwner(candidateId))
        {
            TempData["ErrorMessage"] = "Можете да премахвате умения само от собствения си профил.";
            return RedirectToAction("Index", "Home");
        }

        try
        {
            var result = _candidateService.DeleteSkill(candidateId, skillId);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешно премахване на умение.";
            }
            else
            {
                TempData["SuccessMessage"] = "Умението е премахнато успешно.";
            }

            return RedirectToAction(nameof(Edit), new { id = candidateId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing skill from candidate: {CandidateId}, Skill: {SkillId}", candidateId, skillId);
            TempData["ErrorMessage"] = "Грешка при премахване на умение.";
            return RedirectToAction(nameof(Edit), new { id = candidateId });
        }
    }

    // GET: Candidates/AddEducation/5
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult AddEducation(int id)
    {
        var candidate = GetCandidate(id);
        if (candidate is null)
        {
            TempData["ErrorMessage"] = "Кандидатът не е намерен.";
            return RedirectToAction("Index", "Home");
        }

        // Check if user is the owner of this profile
        if (!IsProfileOwner(id))
        {
            TempData["ErrorMessage"] = "Можете да добавяте образование само към собствения си профил.";
            return RedirectToAction("Index", "Home");
        }

        PopulateCandidateViewBag(id);
        return View(new CandidateEducationViewModel { CandidateId = id, StartDate = DateTime.Now.AddYears(-4) });
    }

    // POST: Candidates/AddEducation
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public IActionResult AddEducation(CandidateEducationViewModel model)
    {
        // Check if user is the owner of this profile
        if (!IsProfileOwner(model.CandidateId))
        {
            TempData["ErrorMessage"] = "Можете да добавяте образование само към собствения си профил.";
            return RedirectToAction("Index", "Home");
        }

        // Trim whitespace from string fields
        if (!string.IsNullOrEmpty(model.Institution))
            model.Institution = model.Institution.Trim();
        if (!string.IsNullOrEmpty(model.FieldOfStudy))
            model.FieldOfStudy = model.FieldOfStudy.Trim();
        if (!string.IsNullOrEmpty(model.Description))
            model.Description = model.Description.Trim();

        // Additional validation for empty strings after trimming
        if (string.IsNullOrWhiteSpace(model.Institution))
        {
            ModelState.AddModelError(nameof(model.Institution), "Учебното заведение е задължително.");
        }
        if (model.StartDate == default(DateTime) || model.StartDate > DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.StartDate), "Моля, въведете валидна начална дата.");
        }
        if (model.EndDate.HasValue && model.EndDate.Value < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "Крайната дата не може да бъде преди началната.");
        }

        if (!ModelState.IsValid)
        {
            PopulateCandidateViewBag(model.CandidateId);
            return View(model);
        }

        try
        {
            var dto = new CreateCandidateEducationRequest
            {
                CandidateId = model.CandidateId,
                Institution = model.Institution,
                Degree = model.Degree.HasValue ? model.Degree.Value.GetDisplayName() : string.Empty,
                FieldOfStudy = model.FieldOfStudy,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                IsCurrentlyEnrolled = model.IsCurrentlyEnrolled,
                Description = model.Description
            };

            var educationId = _candidateService.AddEducation(dto);
            TempData["SuccessMessage"] = "Образованието е добавено успешно.";
            return RedirectToAction(nameof(Details), new { id = model.CandidateId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding education to candidate: {CandidateId}", model.CandidateId);
            ModelState.AddModelError("", "Възникна грешка при добавяне на образованието.");
            PopulateCandidateViewBag(model.CandidateId);
            return View(model);
        }
    }

    // GET: Candidates/EditEducation/5
    [HttpGet]
    [Authorize(Roles = "Candidate")]
    public IActionResult EditEducation(int id)
    {
        try
        {
            // Note: We need to get education from candidate details
            // This is a simplified version - in production you'd have a separate education service method
            var allCandidates = _candidateService.GetAll(new BaseFilter<CandidateFilter>()).ToList();
            CandidateEducationViewModel? education = null;
            int candidateId = 0;

            foreach (var candidate in allCandidates)
            {
                var edu = candidate.Educations?.FirstOrDefault(e => e.Id == id);
                if (edu != null)
                {
                    education = new CandidateEducationViewModel
                    {
                        Id = edu.Id,
                        CandidateId = edu.CandidateId,
                        Institution = edu.Institution,
                        Degree = edu.Degree.TryParseByDisplayName<EducationDegree>(out var parsedDegree) ? parsedDegree : null,
                        FieldOfStudy = edu.FieldOfStudy,
                        StartDate = edu.StartDate,
                        EndDate = edu.EndDate,
                        IsCurrentlyEnrolled = edu.IsCurrentlyEnrolled,
                        Description = edu.Description
                    };
                    candidateId = edu.CandidateId;
                    break;
                }
            }

            if (education is null)
            {
                TempData["ErrorMessage"] = "Записът за образование не е намерен.";
                return RedirectToAction("Index", "Home");
            }

            // Check if user is the owner of this profile
            if (!IsProfileOwner(candidateId))
            {
                TempData["ErrorMessage"] = "Можете да редактирате само собственото си образование.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.CandidateId = candidateId;
            PopulateCandidateViewBag(candidateId);

            return View(education);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading education for edit: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на записа за образование.";
            return RedirectToAction("Index", "Home");
        }
    }

    // POST: Candidates/EditEducation/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public IActionResult EditEducation(int id, CandidateEducationViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        // Check if user is the owner of this profile
        if (!IsProfileOwner(model.CandidateId))
        {
            TempData["ErrorMessage"] = "Можете да редактирате само собственото си образование.";
            return RedirectToAction("Index", "Home");
        }

        // Trim whitespace from string fields
        if (!string.IsNullOrEmpty(model.Institution))
            model.Institution = model.Institution.Trim();
        if (!string.IsNullOrEmpty(model.FieldOfStudy))
            model.FieldOfStudy = model.FieldOfStudy.Trim();
        if (!string.IsNullOrEmpty(model.Description))
            model.Description = model.Description.Trim();

        // Additional validation for empty strings after trimming
        if (string.IsNullOrWhiteSpace(model.Institution))
        {
            ModelState.AddModelError(nameof(model.Institution), "Учебното заведение е задължително.");
        }
        if (model.StartDate == default(DateTime) || model.StartDate > DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.StartDate), "Моля, въведете валидна начална дата.");
        }
        if (model.EndDate.HasValue && model.EndDate.Value < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "Крайната дата не може да бъде преди началната.");
        }

        if (!ModelState.IsValid)
        {
            PopulateCandidateViewBag(model.CandidateId);
            return View(model);
        }

        try
        {
            var dto = new UpdateCandidateEducationRequest
            {
                Id = model.Id,
                Institution = model.Institution,
                Degree = model.Degree.HasValue ? model.Degree.Value.GetDisplayName() : string.Empty,
                FieldOfStudy = model.FieldOfStudy,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                IsCurrentlyEnrolled = model.IsCurrentlyEnrolled,
                Description = model.Description
            };

            var result = _candidateService.EditEducation(dto);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешна актуализация на образованието.";
                PopulateCandidateViewBag(model.CandidateId);
                return View(model);
            }

            TempData["SuccessMessage"] = "Образованието е актуализирано успешно.";
            return RedirectToAction(nameof(Details), new { id = model.CandidateId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating education: {Id}", id);
            ModelState.AddModelError("", "Възникна грешка при актуализиране на образованието.");
            PopulateCandidateViewBag(model.CandidateId);
            return View(model);
        }
    }

    // POST: Candidates/DeleteEducation/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Candidate")]
    public IActionResult DeleteEducation(int id, int candidateId)
    {
        // Check if user is the owner of this profile
        if (!IsProfileOwner(candidateId))
        {
            TempData["ErrorMessage"] = "Можете да изтривате само собственото си образование.";
            return RedirectToAction("Index", "Home");
        }

        try
        {
            var result = _candidateService.DeleteEducation(id);
            if (!result)
            {
                TempData["ErrorMessage"] = "Неуспешно изтриване на образованието.";
            }
            else
            {
                TempData["SuccessMessage"] = "Образованието е изтрито успешно.";
            }

            return RedirectToAction(nameof(Details), new { id = candidateId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting education: {Id}", id);
            TempData["ErrorMessage"] = "Грешка при изтриване на образованието.";
            return RedirectToAction(nameof(Details), new { id = candidateId });
        }
    }

    // POST: Candidates/BulkDownloadCVs
    [HttpPost]
    [Authorize(Roles = "HR,Admin")]
    [ValidateAntiForgeryToken]
    public IActionResult BulkDownloadCVs(int[] selectedCandidateIds)
    {
        try
        {
            var ids = selectedCandidateIds?.Distinct().ToList() ?? new List<int>();
            if (!ids.Any())
            {
                return RespondForBulkDownloadError("Моля, изберете поне един кандидат.");
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
            {
                return RespondForBulkDownloadError("Не може да се идентифицира потребителят.");
            }

            List<int>? allowedCandidateIds = null;
            if (User.IsInRole("HR") && !User.IsInRole("Admin"))
            {
                allowedCandidateIds = GetHrCandidateIds(currentUserId);
                if (!allowedCandidateIds.Any())
                {
                    return RespondForBulkDownloadError("Нямате достъп до кандидати за изтегляне на CV.");
                }
            }

            using var archiveStream = new MemoryStream();
            var downloadedCount = 0;
            var failedCount = 0;
            var sampleErrors = new List<string>();

            using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var candidateId in ids)
                {
                    if (allowedCandidateIds != null && !allowedCandidateIds.Contains(candidateId))
                    {
                        failedCount++;
                        if (sampleErrors.Count < 3)
                        {
                            sampleErrors.Add($"Нямате достъп до кандидат #{candidateId}.");
                        }

                        continue;
                    }

                    var candidate = GetCandidate(candidateId);
                    if (candidate is null)
                    {
                        failedCount++;
                        if (sampleErrors.Count < 3)
                        {
                            sampleErrors.Add($"Кандидат #{candidateId} не е намерен.");
                        }

                        continue;
                    }

                    var cvResult = _candidateService.GetCVData(candidateId);
                    var cvData = cvResult.Data;
                    var cvFileName = cvResult.FileName;
                    if (cvData is null || cvData.Length == 0)
                    {
                        failedCount++;
                        if (sampleErrors.Count < 3)
                        {
                            sampleErrors.Add($"{candidate.FullName} няма качено CV.");
                        }

                        continue;
                    }

                    var entryName = BuildCandidateCvArchiveEntryName(candidate.FullName, candidate.Id, cvFileName);
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                    using var entryStream = entry.Open();
                    entryStream.Write(cvData, 0, cvData.Length);
                    downloadedCount++;
                }
            }

            if (downloadedCount == 0)
            {
                return RespondForBulkDownloadError(sampleErrors.FirstOrDefault() ?? "Не бяха намерени CV файлове за изтегляне.");
            }

            var successMessage = $"Подготвени са {downloadedCount} CV файл{(downloadedCount == 1 ? string.Empty : "а")} в ZIP архив.";
            var infoMessage = failedCount > 0
                ? $"Пропуснати са {failedCount} кандидат{(failedCount == 1 ? string.Empty : "и")}.{(sampleErrors.Any() ? $" Примери: {string.Join(" ", sampleErrors)}" : string.Empty)}"
                : null;

            if (IsAjaxRequest())
            {
                // Base64 encode Cyrillic text for HTTP headers (headers must be ASCII only)
                var encodedSuccessMessage = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(successMessage));
                Response.Headers["X-Download-Success-Message"] = encodedSuccessMessage;
                if (!string.IsNullOrWhiteSpace(infoMessage))
                {
                    var encodedInfoMessage = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(infoMessage));
                    Response.Headers["X-Download-Info-Message"] = encodedInfoMessage;
                }

                return File(archiveStream.ToArray(), "application/zip", $"candidate-cvs-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
            }

            TempData["SuccessMessage"] = successMessage;

            if (!string.IsNullOrWhiteSpace(infoMessage))
            {
                TempData["InfoMessage"] = infoMessage;
            }

            return File(archiveStream.ToArray(), "application/zip", $"candidate-cvs-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk downloading CVs for candidates");
            return RespondForBulkDownloadError("Грешка при създаване на ZIP архива с CV-тата.");
        }
    }

    // GET: Candidates/DownloadCV/5
    [HttpGet]
    public IActionResult DownloadCV(int id)
    {
        try
        {
            var candidate = GetCandidate(id);
            if (candidate is null)
            {
                return NotFound();
            }

            // Check authorization: candidate viewing own CV or HR/Admin
            if (!User.IsInRole("HR") && !User.IsInRole("Admin") && !IsProfileOwner(id))
            {
                return Forbid();
            }

            // Get CV data from database
            var cvResult = _candidateService.GetCVData(id);
            var cvData = cvResult.Data;
            var cvFileName = cvResult.FileName;
            var cvContentType = cvResult.ContentType;

            if (cvData is null || cvData.Length == 0)
            {
                return NotFound("CV файлът не е намерен.");
            }

            var fileName = cvFileName ?? "CV.pdf";
            var contentType = cvContentType ?? "application/pdf";

            return File(cvData, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading CV for candidate: {Id}", id);
            return StatusCode(500, "Възникна грешка при изтегляне на CV файла.");
        }
    }
}
