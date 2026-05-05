using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Reviews;
using HireMe.DomainModel.DTOs.ResponseDTOs.Reviews;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing application reviews and assessments with scores
/// </summary>
public interface IReviewService
{
    IQueryable<ReviewResponse> GetFiltered(BaseFilter<ReviewFilter> filters);
    IQueryable<ReviewResponse> GetAll(BaseFilter<ReviewFilter> filters);
    IQueryable<ReviewResponse> Get(int id);
    int Add(CreateReviewRequest dto);
    bool Edit(int id, UpdateReviewRequest dto);
    bool Delete(int id);
}
