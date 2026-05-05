using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.DTOs.ResponseDTOs.Applications;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing job applications and their status transitions
/// </summary>
public interface IApplicationService
{
    IQueryable<ApplicationResponse> GetFiltered(BaseFilter<ApplicationFilter> filters);
    IQueryable<ApplicationResponse> GetAll(BaseFilter<ApplicationFilter> filters);
    IQueryable<ApplicationResponse> Get(int id);
    int Add(CreateApplicationRequest dto);
    bool UpdateStatus(int id, UpdateApplicationStatusRequest dto);
    bool Delete(int id);
}
