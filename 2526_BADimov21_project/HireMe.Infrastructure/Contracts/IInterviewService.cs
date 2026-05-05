using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Interviews;
using HireMe.DomainModel.DTOs.ResponseDTOs.Interviews;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing interview scheduling, completion, and notes
/// </summary>
public interface IInterviewService
{
    IQueryable<InterviewResponse> GetFiltered(BaseFilter<InterviewFilter> filters);
    IQueryable<InterviewResponse> GetAll(BaseFilter<InterviewFilter> filters);
    IQueryable<InterviewResponse> Get(int id);
    int Add(CreateInterviewRequest dto);
    bool Edit(int id, UpdateInterviewRequest dto);
    bool Complete(int id, CompleteInterviewRequest dto);
    bool Delete(int id);
}
