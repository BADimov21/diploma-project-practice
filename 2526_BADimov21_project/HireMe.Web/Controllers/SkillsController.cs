using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Skills;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HireMe.Web.Controllers;

/// <summary>
/// Controller responsible for managing skills in the system.
/// Provides CRUD operations for skill definitions with role-based access control.
/// </summary>
[Authorize]
public partial class SkillsController : Controller
{
    private readonly ISkillService _skillService;
    private readonly ICandidateService _candidateService;
    private readonly IJobPositionService _jobPositionService;
    private readonly ILogger<SkillsController> _logger;

    public SkillsController(
        ISkillService skillService,
        ICandidateService candidateService,
        IJobPositionService jobPositionService,
        ILogger<SkillsController> logger)
    {
        _skillService = skillService;
        _candidateService = candidateService;
        _jobPositionService = jobPositionService;
        _logger = logger;
    }

    // GET: /Skills
    [HttpGet]
    public IActionResult Index(SkillFilterViewModel filter, int page = 1, int pageSize = 10)
    {
        try
        {
            filter ??= new SkillFilterViewModel();
            page = Math.Max(page, 1);
            pageSize = Math.Max(pageSize, 1);

            var skillFilter = new SkillFilter
            {
                Name = filter.Name
            };

            var baseFilter = new BaseFilter<SkillFilter>
            {
                Filter = skillFilter,
                Page = page,
                PageSize = pageSize
            };

            var skillsQuery = _skillService.GetFiltered(baseFilter);
            var totalCount = skillsQuery.Count();
            var skills = skillsQuery
                .OrderBy(s => s.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new SkillsIndexViewModel
            {
                Skills = skills.Select(s => new SkillListItemViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    YearsOfExperience = s.YearsOfExperience
                }).ToList(),
                Filter = filter,
                TotalCount = totalCount,
                Pagination = new PaginationViewModel
                {
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalItems = totalCount
                }
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading skills list");
            TempData["ErrorMessage"] = "Грешка при зареждане на уменията.";
            return RedirectToAction("Index", "Home");
        }
    }
    
    [HttpGet]
    public IActionResult Details(int id)
    {
        try
        {
            var skill = _skillService.Get(id).FirstOrDefault();
            if (skill is null)
            {
                TempData["ErrorMessage"] = "Умението не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            var relatedCandidates = _candidateService.GetAll(new BaseFilter<HireMe.DomainModel.Filters.CandidateFilter>
                {
                    Filter = new HireMe.DomainModel.Filters.CandidateFilter
                    {
                        SkillIds = new List<int> { id }
                    }
                })
                .OrderBy(c => c.FullName)
                .Select(c => new SkillRelatedCandidateViewModel
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    Email = c.Email,
                    HasCV = c.HasCV
                })
                .ToList();

            var relatedPositions = _jobPositionService.GetAll(new BaseFilter<HireMe.DomainModel.Filters.JobPositionFilter>
                {
                    Filter = new HireMe.DomainModel.Filters.JobPositionFilter
                    {
                        RequiredSkillIds = new List<int> { id }
                    }
                })
                .OrderBy(p => p.Title)
                .Select(p => new SkillRelatedPositionViewModel
                {
                    Id = p.Id,
                    Title = p.Title,
                    IsOpen = p.IsOpen,
                    CreatedByName = p.CreatedByName
                })
                .ToList();

            var viewModel = new SkillDetailsViewModel
            {
                Id = skill.Id,
                Name = skill.Name,
                CandidatesCount = relatedCandidates.Count,
                PositionsCount = relatedPositions.Count,
                RelatedCandidates = relatedCandidates,
                RelatedPositions = relatedPositions
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading skill details for ID {Id}", id);
            TempData["ErrorMessage"] = "Грешка при зареждане на детайлите на умението.";
            return RedirectToAction(nameof(Index));
        }
    }

    // GET: /Skills/Create
    [HttpGet]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Create()
    {
        return View(new CreateSkillViewModel());
    }

    // POST: /Skills/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "HR,Admin")]
    public IActionResult Create(CreateSkillViewModel model)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Use GetOrCreate instead of manual duplicate check
            // This ensures consistency with auto-creation from Job Positions
            var skillId = _skillService.GetOrCreate(model.Name);
            
            // Check if skill was just created or already existed
            var skill = GetSkill(skillId);
            if (skill is not null)
            {
                TempData["SuccessMessage"] = $"Умението '{skill.Name}' вече е налично в системата.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating skill");
            TempData["ErrorMessage"] = "Възникна грешка при създаване на умението. Моля, опитайте отново.";
            ModelState.AddModelError("", "Възникна грешка при създаване на умението. Моля, опитайте отново.");
            return View(model);
        }
    }

    // GET: /Skills/Edit/5
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id)
    {
        try
        {
            var skill = GetSkill(id);
            if (skill is null)
            {
                TempData["ErrorMessage"] = "Умението не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new EditSkillViewModel
            {
                Id = skill.Id,
                Name = skill.Name
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading skill for editing");
            TempData["ErrorMessage"] = "Грешка при зареждане на умението.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Skills/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id, EditSkillViewModel model)
    {
        try
        {
            if (id != model.Id)
            {
                TempData["ErrorMessage"] = "Невалиден ИД на умение.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updateRequest = new UpdateSkillRequest
            {
                Name = model.Name
            };

            var success = _skillService.Edit(id, updateRequest);

            if (!success)
            {
                TempData["ErrorMessage"] = "Умението не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = $"Умението '{model.Name}' е актуализирано успешно!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error editing skill with ID {Id}", id);
            TempData["ErrorMessage"] = "Възникна грешка при актуализиране на умението. Моля, опитайте отново.";
            ModelState.AddModelError("", "Възникна грешка при актуализиране на умението. Моля, опитайте отново.");
            return View(model);
        }
    }

    // POST: /Skills/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        try
        {
            var skill = GetSkill(id);
            if (skill is null)
            {
                TempData["ErrorMessage"] = "Умението не е намерено.";
                return RedirectToAction(nameof(Index));
            }

            var deleted = _skillService.Delete(id);

            if (deleted)
            {
                TempData["SuccessMessage"] = $"Умението '{skill.Name}' е изтрито успешно!";
            }
            else
            {
                TempData["ErrorMessage"] = "Неуспешно изтриване на умение. То може да се използва в позиции или кандидати.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting skill with ID {Id}", id);
            TempData["ErrorMessage"] = "Грешка при изтриване на умението.";
            return RedirectToAction(nameof(Index));
        }
    }

}
