using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Interviews;
using HireMe.DomainModel.DTOs.ResponseDTOs.Interviews;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing interview scheduling, completion, and tracking.
/// Handles interview creation, editing, completion with notes, and deletion.
/// </summary>
public partial class InterviewService : IInterviewService
{
    private readonly HireMeDbContext _db;

    public InterviewService(HireMeDbContext db)
    {
        _db = db;
    }

    public IQueryable<InterviewResponse> GetFiltered(BaseFilter<InterviewFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(query);
    }

    public IQueryable<InterviewResponse> GetAll(BaseFilter<InterviewFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(ApplyPagination(query, filters.Page, filters.PageSize));
    }

    public IQueryable<InterviewResponse> Get(int id)
    {
        return ApplyMapping(GetAllFromDatabase().Where(i => i.Id == id));
    }

    public int Add(CreateInterviewRequest dto)
    {
        // Get CandidateId from Application
        var application = _db.Applications.Where(a => a.Id == dto.ApplicationId).SingleOrDefault();
        if (application is null)
        {
            throw new InvalidOperationException($"Кандидатура с ID {dto.ApplicationId} не е намерена");
        }
        
        var interview = new Interview
        {
            ApplicationId = dto.ApplicationId,
            CandidateId = application.CandidateId,
            InterviewerId = dto.InterviewerId,
            ScheduledAt = dto.ScheduledAt,
            Notes = dto.Notes
        };

        _db.Interviews.Add(interview);
        _db.SaveChanges();

        return interview.Id;
    }

    public bool Edit(int id, UpdateInterviewRequest dto)
    {
        var interview = GetAllFromDatabase().Where(i => i.Id == id).SingleOrDefault();
        if (interview is null)
        {
            return false;
        }

        if (dto.ScheduledAt.HasValue)
        {
            interview.ScheduledAt = dto.ScheduledAt.Value;
        }
        if (dto.InterviewerId.HasValue)
        {
            interview.InterviewerId = dto.InterviewerId.Value;
        }
        if (dto.Notes is not null)
        {
            interview.Notes = dto.Notes;
        }
        if (dto.CompletedAt.HasValue)
        {
            interview.CompletedAt = dto.CompletedAt;
        }

        return _db.SaveChanges() > 0;
    }

    public bool Complete(int id, CompleteInterviewRequest dto)
    {
        var interview = GetAllFromDatabase().Where(i => i.Id == id).SingleOrDefault();
        if (interview is null)
        {
            return false;
        }

        interview.CompletedAt = dto.CompletedAt;
        if (dto.Notes is not null)
        {
            interview.Notes = dto.Notes;
        }

        return _db.SaveChanges() > 0;
    }

    public bool Delete(int id)
    {
        var interview = GetAllFromDatabase().Where(i => i.Id == id).SingleOrDefault();
        if (interview is null)
        {
            return false;
        }

        _db.Interviews.Remove(interview);
        return _db.SaveChanges() > 0;
    }

}
