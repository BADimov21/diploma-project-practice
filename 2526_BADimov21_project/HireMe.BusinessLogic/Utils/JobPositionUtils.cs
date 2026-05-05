using HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;

namespace HireMe.BusinessLogic.Services;

public partial class JobPositionService
{
    private IQueryable<JobPosition> ApplyPagination(IQueryable<JobPosition> query, int page, int pageSize)
    {
        // Apply paging after filters and visibility scope have been composed.
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<JobPosition> ApplyFreeTextSearch(IQueryable<JobPosition> query, string text)
    {
        return query.Where(jp => jp.Title.Contains(text) ||
                                 (jp.Description != null && jp.Description.Contains(text)) ||
                                 jp.JobPositionSkills.Any(jps => jps.Skill.Name.Contains(text)));
    }

    private IQueryable<JobPositionResponse> ApplyMapping(IQueryable<JobPosition> query)
    {
        return (from jobPosition in query
                join user in _db.Users on jobPosition.CreatedBy equals user.Id
                select new JobPositionResponse
                {
                    Id = jobPosition.Id,
                    Title = jobPosition.Title,
                    Description = jobPosition.Description,
                    CreatedBy = jobPosition.CreatedBy,
                    CreatedByName = user.FullName,
                    CreatedAt = jobPosition.CreatedAt,
                    ClosedAt = jobPosition.ClosedAt,
                    IsOpen = jobPosition.IsOpen,
                    RequiredSkills = (from jps in _db.JobPositionSkills
                                      join skill in _db.Skills on jps.SkillId equals skill.Id
                                      where jps.JobPositionId == jobPosition.Id
                                      select new JobPositionSkillResponse
                                      {
                                          SkillId = skill.Id,
                                          SkillName = skill.Name,
                                          IsRequired = jps.IsRequired,
                                          Weight = jps.Weight
                                      }).ToList()
                });
    }

    private IQueryable<JobPosition> ApplyFilters(IQueryable<JobPosition> query, JobPositionFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (filters.IsOpen is not null)
        {
            query = query.Where(jp => jp.IsOpen == filters.IsOpen);
        }

        if (filters.CreatedBy is not null)
        {
            query = query.Where(jp => jp.CreatedBy == filters.CreatedBy);
        }

        if (!string.IsNullOrWhiteSpace(filters.CreatedByName))
        {
            query = query.Where(jp => jp.CreatedByNavigation.FullName.Contains(filters.CreatedByName));
        }

        if (filters.RequiredSkillIds is not null && filters.RequiredSkillIds.Any())
        {
            query = query.Where(jp => jp.JobPositionSkills.Any(jps => filters.RequiredSkillIds.Contains(jps.SkillId)));
        }

        if (filters.CreatedAfter is not null)
        {
            query = query.Where(jp => jp.CreatedAt >= filters.CreatedAfter.Value.Date);
        }

        if (filters.CreatedBefore is not null)
        {
            query = query.Where(jp => jp.CreatedAt < filters.CreatedBefore.Value.Date.AddDays(1));
        }

        if (filters.ClosedAfter is not null)
        {
            query = query.Where(jp => jp.ClosedAt != null && jp.ClosedAt >= filters.ClosedAfter.Value.Date);
        }

        if (filters.ClosedBefore is not null)
        {
            query = query.Where(jp => jp.ClosedAt != null && jp.ClosedAt < filters.ClosedBefore.Value.Date.AddDays(1));
        }

        return query;
    }

    private IQueryable<JobPosition> GetAllFromDatabase()
    {
        return _db.JobPositions.AsQueryable();
    }

    private IQueryable<JobPosition> ApplyVisibilityScope(IQueryable<JobPosition> query)
    {
        // Open positions are public, but admins and owning HR users can also see archived ones.
        if (_currentUserService.IsInRole("Admin"))
        {
            return query;
        }

        if (_currentUserService.IsInRole("HR"))
        {
            return _currentUserService.UserId.HasValue
                ? query.Where(jp => jp.IsOpen || jp.CreatedBy == _currentUserService.UserId.Value)
                : query.Where(jp => jp.IsOpen);
        }

        return query.Where(jp => jp.IsOpen);
    }
}
