using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;
using HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing job positions, required skills, and position archiving
/// </summary>
public interface IJobPositionService
{
    IQueryable<JobPositionResponse> GetAll(BaseFilter<JobPositionFilter> filters);
    IQueryable<JobPositionResponse> Get(int id);
    int Add(CreateJobPositionRequest dto);
    bool Edit(int id, UpdateJobPositionRequest dto);
    bool Archive(int id, ArchiveJobPositionRequest dto);
    bool Delete(int id);
}
