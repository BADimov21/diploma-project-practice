using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;
using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.DomainModel.DTOs.ResponseDTOs.CandidateEducation;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing candidate profiles, skills, education, and related operations.
/// Handles CRUD operations for candidates and their associated data.
/// </summary>
public partial class CandidateService : ICandidateService
{
    private readonly HireMeDbContext _db;
    private readonly ILogger<CandidateService> _logger;

    /// <summary>
    /// Initializes a new instance of the CandidateService with database context and logger.
    /// </summary>
    /// <param name="db">The database context for data access.</param>
    /// <param name="logger">Logger for tracking operations and errors.</param>
    public CandidateService(HireMeDbContext db, ILogger<CandidateService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all candidates with optional filtering, searching, and pagination.
    /// </summary>
    /// <param name="filters">Filter criteria including free text search, pagination, and specific filters.</param>
    /// <returns>Queryable collection of candidate response DTOs.</returns>
    public IQueryable<CandidateResponse> GetAll(BaseFilter<CandidateFilter> filters)
    {
        _logger.LogInformation("Retrieving candidates with filters: FreeTextSearch={Search}, Page={Page}, PageSize={PageSize}",
            filters.FreeTextSearch, filters.Page, filters.PageSize);

        var query = GetAllFromDatabase();

        if (!string.IsNullOrWhiteSpace(filters.FreeTextSearch))
        {
            query = ApplyFreeTextSearch(query, filters.FreeTextSearch);
        }

        query = ApplyFilters(query, filters.Filter);

        return ApplyMapping(ApplyPagination(query, filters.Page, filters.PageSize));
    }

    /// <summary>
    /// Retrieves a single candidate by their unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the candidate.</param>
    /// <returns>Queryable collection containing the candidate or empty if not found.</returns>
    public IQueryable<CandidateResponse> Get(int id)
    {
        _logger.LogDebug("Retrieving candidate with ID {CandidateId}", id);
        return ApplyMapping(GetAllFromDatabase().Where(c => c.Id == id));
    }

    /// <summary>
    /// Creates a new candidate profile.
    /// </summary>
    /// <param name="dto">The candidate creation data transfer object.</param>
    /// <returns>The ID of the newly created candidate.</returns>
    /// <exception cref="InvalidOperationException">Thrown when candidate creation fails.</exception>
    public int Add(CreateCandidateRequest dto)
    {
        try
        {
            _logger.LogInformation("Creating candidate for user {UserId}", dto.UserId);

            var candidate = new Candidate
            {
                UserId = dto.UserId,
                CVData = dto.CVData,
                CVFileName = dto.CVFileName,
                CVContentType = dto.CVContentType,
                Notes = dto.Notes,
                CreatedAt = DateTime.Now
            };

            _db.Candidates.Add(candidate);
            _db.SaveChanges();

            _logger.LogInformation("Successfully created candidate with ID {CandidateId}", candidate.Id);
            return candidate.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating candidate for user {UserId}", dto.UserId);
            throw new InvalidOperationException("Неуспешно създаване на кандидат. Вижте вътрешното изключение за подробности.", ex);
        }
    }

    /// <summary>
    /// Edits an existing candidate's information.
    /// </summary>
    /// <param name="id">The unique identifier of the candidate.</param>
    /// <param name="dto">The candidate update data transfer object.</param>
    /// <returns>True if the update was successful, false if candidate not found.</returns>
    public bool Edit(int id, UpdateCandidateRequest dto)
    {
        try
        {
            _logger.LogInformation("Updating candidate {CandidateId}", id);

            var candidate = _db.Candidates.FirstOrDefault(c => c.Id == id);
            if (candidate is null)
            {
                _logger.LogWarning("Candidate {CandidateId} not found for update", id);
                return false;
            }

            if (dto.CVData is not null)
            {
                candidate.CVData = dto.CVData;
            }
            if (dto.CVFileName is not null)
            {
                candidate.CVFileName = dto.CVFileName;
            }
            if (dto.CVContentType is not null)
            {
                candidate.CVContentType = dto.CVContentType;
            }
            
            // Always update Notes (allows clearing and updating)
            candidate.Notes = dto.Notes;

            var result = _db.SaveChanges() > 0;
            
            if (result)
            {
                _logger.LogInformation("Successfully updated candidate {CandidateId}", id);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating candidate {CandidateId}", id);
            return false;
        }
    }

    /// <summary>
    /// Deletes a candidate profile from the system.
    /// </summary>
    /// <param name="id">The unique identifier of the candidate to delete.</param>
    /// <returns>True if deletion was successful, false if candidate not found.</returns>
    public bool Delete(int id)
    {
        try
        {
            _logger.LogInformation("Deleting candidate {CandidateId}", id);

            var candidate = GetAllFromDatabase().Where(c => c.Id == id).SingleOrDefault();
            if (candidate is null)
            {
                _logger.LogWarning("Candidate {CandidateId} not found for deletion", id);
                return false;
            }

            _db.Candidates.Remove(candidate);
            var result = _db.SaveChanges() > 0;

            if (result)
            {
                _logger.LogInformation("Successfully deleted candidate {CandidateId}", id);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting candidate {CandidateId}", id);
            return false;
        }
    }

    public bool AddSkill(int candidateId, AddCandidateSkillRequest dto)
    {
        // Verify candidate exists
        var candidateExists = _db.Candidates.Any(c => c.Id == candidateId);
        if (!candidateExists)
        {
            throw new InvalidOperationException($"Кандидат с ID {candidateId} не е намерен.");
        }

        // Verify skill exists
        var skillExists = _db.Skills.Any(s => s.Id == dto.SkillId);
        if (!skillExists)
        {
            throw new InvalidOperationException($"Умение с ID {dto.SkillId} не е намерено.");
        }

        // Check if candidate already has this skill
        var existingSkill = _db.CandidateSkills
            .FirstOrDefault(cs => cs.CandidateId == candidateId && cs.SkillId == dto.SkillId);

        if (existingSkill != null)
        {
            // Update the existing skill's start date if provided
            if (dto.StartedSkillAt.HasValue)
            {
                existingSkill.StartedSkillAt = dto.StartedSkillAt;
                return _db.SaveChanges() > 0;
            }
            // Skill already exists, return true (success - no need to add again)
            return true;
        }

        // Add new skill
        var candidateSkill = new CandidateSkill
        {
            CandidateId = candidateId,
            SkillId = dto.SkillId,
            StartedSkillAt = dto.StartedSkillAt
        };

        _db.CandidateSkills.Add(candidateSkill);
        var saved = _db.SaveChanges();
        
        if (saved == 0)
        {
            throw new InvalidOperationException("Неуспешно записване на умението на кандидата в базата данни.");
        }

        return true;
    }

    public bool DeleteSkill(int candidateId, int skillId)
    {
        var candidateSkill = _db.CandidateSkills
            .FirstOrDefault(cs => cs.CandidateId == candidateId && cs.SkillId == skillId);

        if (candidateSkill == null)
        {
            return false; // Skill not found for this candidate
        }

        _db.CandidateSkills.Remove(candidateSkill);
        return _db.SaveChanges() > 0;
    }

    public int AddEducation(CreateCandidateEducationRequest dto)
    {
        // Verify candidate exists
        var candidateExists = _db.Candidates.Any(c => c.Id == dto.CandidateId);
        if (!candidateExists)
        {
            throw new InvalidOperationException($"Кандидат с ID {dto.CandidateId} не е намерен.");
        }

        dto.Degree = dto.Degree?.Trim() ?? string.Empty;
        if (dto.Degree.Length < 2 || dto.Degree.Length > 100)
        {
            throw new InvalidOperationException("Невалидна образователна степен.");
        }

        var education = new CandidateEducation
        {
            CandidateId = dto.CandidateId,
            Institution = dto.Institution,
            Degree = dto.Degree,
            FieldOfStudy = dto.FieldOfStudy,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsCurrentlyEnrolled = dto.IsCurrentlyEnrolled,
            Description = dto.Description,
            CreatedAt = DateTime.Now
        };

        _db.CandidateEducations.Add(education);
        var saved = _db.SaveChanges();

        if (saved == 0)
        {
            throw new InvalidOperationException("Неуспешно записване на образованието в базата данни.");
        }

        return education.Id;
    }

    public bool EditEducation(UpdateCandidateEducationRequest dto)
    {
        var education = _db.CandidateEducations.Where(e => e.Id == dto.Id).SingleOrDefault();
        if (education is null)
        {
            return false;
        }

        if (dto.Institution is not null)
        {
            education.Institution = dto.Institution;
        }
        if (dto.Degree is not null)
        {
            education.Degree = dto.Degree;
        }
        if (dto.FieldOfStudy is not null)
        {
            education.FieldOfStudy = dto.FieldOfStudy;
        }
        if (dto.StartDate.HasValue)
        {
            education.StartDate = dto.StartDate.Value;
        }
        if (dto.EndDate.HasValue)
        {
            education.EndDate = dto.EndDate;
        }
        if (dto.IsCurrentlyEnrolled.HasValue)
        {
            education.IsCurrentlyEnrolled = dto.IsCurrentlyEnrolled.Value;
        }
        if (dto.Description is not null)
        {
            education.Description = dto.Description;
        }

        return _db.SaveChanges() > 0;
    }

    public bool DeleteEducation(int educationId)
    {
        var education = _db.CandidateEducations.Where(e => e.Id == educationId).SingleOrDefault();
        if (education is null)
        {
            return false;
        }

        _db.CandidateEducations.Remove(education);
        return _db.SaveChanges() > 0;
    }

    public CandidateCvDataResponse GetCVData(int candidateId)
    {
        var candidate = GetAllFromDatabase()
            .Where(c => c.Id == candidateId)
            .Select(c => new { c.CVData, c.CVFileName, c.CVContentType })
            .FirstOrDefault();

        if (candidate == null)
        {
            return new CandidateCvDataResponse();
        }

        return new CandidateCvDataResponse
        {
            Data = candidate.CVData,
            FileName = candidate.CVFileName,
            ContentType = candidate.CVContentType
        };
    }

}
