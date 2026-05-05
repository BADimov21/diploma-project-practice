using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Skills;
using HireMe.DomainModel.DTOs.ResponseDTOs.Skills;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing skills in the system with GetOrCreate functionality
/// </summary>
public interface ISkillService
{
    IQueryable<SkillResponse> GetFiltered(BaseFilter<SkillFilter> filters);
    IQueryable<SkillResponse> GetAll(BaseFilter<SkillFilter> filters);
    IQueryable<SkillResponse> Get(int id);
    int Add(CreateSkillRequest dto);
    bool Edit(int id, UpdateSkillRequest dto);
    bool Delete(int id);
    int GetOrCreate(string skillName); // Returns existing skill ID or creates new one
}
