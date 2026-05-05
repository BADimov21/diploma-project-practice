using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;
using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service contract for managing candidate profiles, skills, education, and CV documents
/// </summary>
public interface ICandidateService
{
    IQueryable<CandidateResponse> GetAll(BaseFilter<CandidateFilter> filters);
    IQueryable<CandidateResponse> Get(int id);
    int Add(CreateCandidateRequest dto);
    bool Edit(int id, UpdateCandidateRequest dto);
    bool Delete(int id);
    CandidateCvDataResponse GetCVData(int candidateId);
    bool AddSkill(int candidateId, AddCandidateSkillRequest dto);
    bool DeleteSkill(int candidateId, int skillId);
    int AddEducation(CreateCandidateEducationRequest dto);
    bool EditEducation(UpdateCandidateEducationRequest dto);
    bool DeleteEducation(int educationId);
}
