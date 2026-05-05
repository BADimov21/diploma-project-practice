using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Skills;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;

namespace HireMe.BusinessLogic.Services;

public partial class SkillService
{
    private IQueryable<Skill> ApplyPagination(IQueryable<Skill> query, int page, int pageSize)
    {
        // Paging stays at the end so the same query can be reused for totals and projections.
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<Skill> ApplyFreeTextSearch(IQueryable<Skill> query, string text)
    {
        // Skills search is intentionally narrow: the skill name is the canonical search key.
        return query.Where(s => s.Name.Contains(text));
    }

    private IQueryable<SkillResponse> ApplyMapping(IQueryable<Skill> query)
    {
        return query.Select(skill => new SkillResponse
        {
            Id = skill.Id,
            Name = skill.Name,
            YearsOfExperience = null
        });
    }

    private IQueryable<Skill> ApplyFilters(IQueryable<Skill> query, SkillFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (!string.IsNullOrEmpty(filters.Name))
        {
            query = query.Where(s => s.Name.Contains(filters.Name));
        }

        if (filters.CandidateId is not null)
        {
            query = query.Where(s => s.CandidateSkills.Any(cs => cs.CandidateId == filters.CandidateId));
        }

        if (filters.JobPositionId is not null)
        {
            query = query.Where(s => s.JobPositionSkills.Any(jps => jps.JobPositionId == filters.JobPositionId));
        }

        if (filters.IsRequiredInAnyPosition == true)
        {
            query = query.Where(s => s.JobPositionSkills.Any());
        }

        return query;
    }

    private IQueryable<Skill> BuildFilteredQuery(BaseFilter<SkillFilter> filters)
    {
        var query = GetAllFromDatabase();

        if (!string.IsNullOrEmpty(filters.FreeTextSearch))
        {
            query = ApplyFreeTextSearch(query, filters.FreeTextSearch);
        }

        return ApplyFilters(query, filters.Filter);
    }

    private IQueryable<Skill> GetAllFromDatabase()
    {
        return _db.Skills.AsQueryable();
    }
}
