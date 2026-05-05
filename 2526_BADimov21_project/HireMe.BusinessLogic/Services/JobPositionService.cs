using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;
using HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing job positions, required skills, and archiving.
/// Handles job position CRUD operations and tracks created/archived by users.
/// </summary>
public partial class JobPositionService : IJobPositionService
{
    private readonly HireMeDbContext _db;
    private readonly ICurrentUserService _currentUserService;

    public JobPositionService(HireMeDbContext db, ICurrentUserService currentUserService)
    {
        _db = db;
        _currentUserService = currentUserService;
    }

    public IQueryable<JobPositionResponse> GetAll(BaseFilter<JobPositionFilter> filters)
    {
        var scopedQuery = ApplyVisibilityScope(GetAllFromDatabase());

        if (!string.IsNullOrWhiteSpace(filters.FreeTextSearch))
        {
            scopedQuery = ApplyFreeTextSearch(scopedQuery, filters.FreeTextSearch);
        }

        scopedQuery = ApplyFilters(scopedQuery, filters.Filter);
        return ApplyMapping(ApplyPagination(scopedQuery, filters.Page, filters.PageSize));
    }

    public IQueryable<JobPositionResponse> Get(int id)
    {
        return ApplyMapping(ApplyVisibilityScope(GetAllFromDatabase()).Where(jp => jp.Id == id));
    }

    public int Add(CreateJobPositionRequest dto)
    {
        var jobPosition = new JobPosition
        {
            Title = dto.Title,
            Description = dto.Description,
            CreatedBy = _currentUserService.UserId ?? 1, // Fallback to 1 if not authenticated
            CreatedAt = DateTime.Now,
            IsOpen = true
        };

        _db.JobPositions.Add(jobPosition);
        _db.SaveChanges();

        // Add required skills
        if (dto.RequiredSkills is not null && dto.RequiredSkills.Any())
        {
            foreach (var skillRequest in dto.RequiredSkills)
            {
                var jobPositionSkill = new JobPositionSkill
                {
                    JobPositionId = jobPosition.Id,
                    SkillId = skillRequest.SkillId,
                    IsRequired = skillRequest.IsRequired,
                    Weight = skillRequest.Weight
                };
                _db.JobPositionSkills.Add(jobPositionSkill);
            }
            _db.SaveChanges();
        }

        return jobPosition.Id;
    }

    public bool Edit(int id, UpdateJobPositionRequest dto)
    {
        var jobPosition = GetAllFromDatabase().Where(jp => jp.Id == id).SingleOrDefault();
        if (jobPosition is null)
        {
            return false;
        }

        if (dto.Title is not null)
        {
            jobPosition.Title = dto.Title;
        }
        if (dto.Description is not null)
        {
            jobPosition.Description = dto.Description;
        }
        if (dto.IsOpen.HasValue)
        {
            jobPosition.IsOpen = dto.IsOpen.Value;
        }

        return _db.SaveChanges() > 0;
    }

    public bool Archive(int id, ArchiveJobPositionRequest dto)
    {
        var jobPosition = GetAllFromDatabase().Where(jp => jp.Id == id).SingleOrDefault();
        if (jobPosition is null)
        {
            return false;
        }

        jobPosition.IsOpen = false;
        jobPosition.ClosedAt = dto.ClosedAt ?? DateTime.Now;

        return _db.SaveChanges() > 0;
    }

    public bool Delete(int id)
    {
        var jobPosition = _db.JobPositions
            .Include(jp => jp.Applications)
                .ThenInclude(app => app.Interviews)
            .Include(jp => jp.Applications)
                .ThenInclude(app => app.ApplicationReviews)
            .Include(jp => jp.JobPositionSkills)
            .Where(jp => jp.Id == id)
            .SingleOrDefault();
            
        if (jobPosition is null)
        {
            return false;
        }

        // Delete related data in the correct order to avoid foreign key constraint violations
        
        // 1. Delete all Interviews related to Applications of this JobPosition
        foreach (var application in jobPosition.Applications)
        {
            if (application.Interviews.Any())
            {
                _db.Interviews.RemoveRange(application.Interviews);
            }
        }
        
        // 2. Delete all ApplicationReviews related to Applications of this JobPosition
        foreach (var application in jobPosition.Applications)
        {
            if (application.ApplicationReviews.Any())
            {
                _db.ApplicationReviews.RemoveRange(application.ApplicationReviews);
            }
        }
        
        // 3. Delete all Applications of this JobPosition
        if (jobPosition.Applications.Any())
        {
            _db.Applications.RemoveRange(jobPosition.Applications);
        }
        
        // 4. Delete all JobPositionSkills of this JobPosition
        if (jobPosition.JobPositionSkills.Any())
        {
            _db.JobPositionSkills.RemoveRange(jobPosition.JobPositionSkills);
        }
        
        // 5. Finally delete the JobPosition itself
        _db.JobPositions.Remove(jobPosition);
        
        return _db.SaveChanges() > 0;
    }

}
