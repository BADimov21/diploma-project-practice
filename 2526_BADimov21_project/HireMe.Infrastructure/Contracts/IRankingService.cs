using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for ranking candidates based on skills, experience, and reviews
/// </summary>
public interface IRankingService
{
    IQueryable<CandidateRankingResponse> RankCandidatesForPosition(int jobPositionId);
}
