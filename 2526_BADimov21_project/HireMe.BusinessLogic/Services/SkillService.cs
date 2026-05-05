using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Skills;
using HireMe.DomainModel.DTOs.ResponseDTOs.Skills;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing skills in the system.
/// Provides GetOrCreate functionality to avoid duplicate skills.
/// </summary>
public partial class SkillService : ISkillService
{
    private readonly HireMeDbContext _db;

    public SkillService(HireMeDbContext db)
    {
        _db = db;
    }

    public IQueryable<SkillResponse> GetFiltered(BaseFilter<SkillFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(query);
    }

    public IQueryable<SkillResponse> GetAll(BaseFilter<SkillFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(ApplyPagination(query, filters.Page, filters.PageSize));
    }

    public IQueryable<SkillResponse> Get(int id)
    {
        return ApplyMapping(GetAllFromDatabase().Where(s => s.Id == id));
    }

    public int Add(CreateSkillRequest dto)
    {
        var skill = new Skill
        {
            Name = dto.Name
        };

        _db.Skills.Add(skill);
        _db.SaveChanges();

        return skill.Id;
    }

    public bool Delete(int id)
    {
        var skill = GetAllFromDatabase().Where(s => s.Id == id).SingleOrDefault();
        if (skill is null)
        {
            return false;
        }

        _db.Skills.Remove(skill);
        return _db.SaveChanges() > 0;
    }

    public bool Edit(int id, UpdateSkillRequest dto)
    {
        var skill = _db.Skills.Find(id);
        if (skill is null)
        {
            return false;
        }

        skill.Name = dto.Name;
        return _db.SaveChanges() > 0;
    }

    public int GetOrCreate(string skillName)
    {
        if (string.IsNullOrWhiteSpace(skillName))
        {
            throw new ArgumentException("Името на умението не може да бъде празно", nameof(skillName));
        }

        // Trim and normalize the skill name
        skillName = skillName.Trim();

        // Check if skill already exists (case-insensitive)
        var existingSkill = GetAllFromDatabase()
            .FirstOrDefault(s => s.Name.ToLower() == skillName.ToLower());

        if (existingSkill != null)
        {
            return existingSkill.Id;
        }

        try
        {
            // Create new skill if it doesn't exist
            var newSkill = new Skill
            {
                Name = skillName
            };

            _db.Skills.Add(newSkill);
            _db.SaveChanges();

            return newSkill.Id;
        }
        catch (DbUpdateException)
        {
            // Handle race condition: skill was created by another thread/request
            // after our check but before our insert (due to unique constraint)
            var skill = GetAllFromDatabase()
                .FirstOrDefault(s => s.Name.ToLower() == skillName.ToLower());

            if (skill != null)
            {
                return skill.Id;
            }

            // Re-throw if it's a different database error
            throw;
        }
    }

}
