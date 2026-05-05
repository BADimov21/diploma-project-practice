using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Interviews;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

public partial class InterviewService
{
    private IQueryable<Interview> ApplyPagination(IQueryable<Interview> query, int page, int pageSize)
    {
        // Keep the query composable before pagination is applied.
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<Interview> ApplyFreeTextSearch(IQueryable<Interview> query, string text)
    {
        // Interview search touches the candidate, interviewer, notes, and related job title.
        return query
            .Include(i => i.Candidate)
                .ThenInclude(c => c.User)
            .Include(i => i.Interviewer)
            .Include(i => i.Application)
                .ThenInclude(a => a.JobPosition)
            .Where(i => i.Candidate.User.FullName.Contains(text) ||
                        i.Interviewer.FullName.Contains(text) ||
                        (i.Notes != null && i.Notes.Contains(text)) ||
                        (i.Application.JobPosition != null && i.Application.JobPosition.Title.Contains(text)));
    }

    private IQueryable<InterviewResponse> ApplyMapping(IQueryable<Interview> query)
    {
        return (from interview in query
                join candidate in _db.Candidates on interview.CandidateId equals candidate.Id
                join candidateUser in _db.Users on candidate.UserId equals candidateUser.Id
                join interviewer in _db.Users on interview.InterviewerId equals interviewer.Id
                select new InterviewResponse
                {
                    Id = interview.Id,
                    ApplicationId = interview.ApplicationId,
                    CandidateId = interview.CandidateId,
                    CandidateName = candidateUser.FullName,
                    InterviewerId = interview.InterviewerId,
                    InterviewerName = interviewer.FullName,
                    ScheduledAt = interview.ScheduledAt,
                    Notes = interview.Notes,
                    CompletedAt = interview.CompletedAt
                });
    }

    private IQueryable<Interview> ApplyFilters(IQueryable<Interview> query, InterviewFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (filters.ApplicationIds is { Count: > 0 })
        {
            query = query.Where(i => filters.ApplicationIds.Contains(i.ApplicationId));
        }

        if (filters.ApplicationId is not null)
        {
            query = query.Where(i => i.ApplicationId == filters.ApplicationId);
        }

        if (filters.CandidateId is not null)
        {
            query = query.Where(i => i.CandidateId == filters.CandidateId);
        }

        if (filters.InterviewerId is not null)
        {
            query = query.Where(i => i.InterviewerId == filters.InterviewerId);
        }

        if (filters.ScheduledAfter is not null)
        {
            query = query.Where(i => i.ScheduledAt >= filters.ScheduledAfter.Value.Date);
        }

        if (filters.ScheduledBefore is not null)
        {
            query = query.Where(i => i.ScheduledAt < filters.ScheduledBefore.Value.Date.AddDays(1));
        }

        if (filters.CompletedAfter is not null)
        {
            query = query.Where(i => i.CompletedAt != null && i.CompletedAt >= filters.CompletedAfter.Value.Date);
        }

        if (filters.CompletedBefore is not null)
        {
            query = query.Where(i => i.CompletedAt != null && i.CompletedAt < filters.CompletedBefore.Value.Date.AddDays(1));
        }

        if (filters.IsCompleted == true)
        {
            query = query.Where(i => i.CompletedAt != null);
        }
        else if (filters.IsCompleted == false)
        {
            query = query.Where(i => i.CompletedAt == null);
        }

        return query;
    }

    private IQueryable<Interview> BuildFilteredQuery(BaseFilter<InterviewFilter> filters)
    {
        var query = GetAllFromDatabase();

        if (!string.IsNullOrWhiteSpace(filters.FreeTextSearch))
        {
            query = ApplyFreeTextSearch(query, filters.FreeTextSearch);
        }

        return ApplyFilters(query, filters.Filter);
    }

    private IQueryable<Interview> GetAllFromDatabase()
    {
        return _db.Interviews.AsQueryable();
    }
}
