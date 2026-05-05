using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.DTOs.ResponseDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

public partial class ApplicationService
{
    private bool IsValidStatusTransition(ApplicationStatus current, ApplicationStatus next)
    {
        // The state machine is centralized so all callers enforce the same workflow rules.
        var validTransitions = GetValidNextStatuses(current);
        return validTransitions.Contains(next);
    }

    private List<ApplicationStatus> GetValidNextStatuses(ApplicationStatus current)
    {
        return current switch
        {
            ApplicationStatus.Applied => new List<ApplicationStatus>
            {
                ApplicationStatus.Screening,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Screening => new List<ApplicationStatus>
            {
                ApplicationStatus.Interview,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Interview => new List<ApplicationStatus>
            {
                ApplicationStatus.TechnicalTest,
                ApplicationStatus.Offer,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.TechnicalTest => new List<ApplicationStatus>
            {
                ApplicationStatus.Offer,
                ApplicationStatus.Interview,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Offer => new List<ApplicationStatus>
            {
                ApplicationStatus.Hired,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Hired => new List<ApplicationStatus>(),
            ApplicationStatus.Rejected => new List<ApplicationStatus>(),
            _ => new List<ApplicationStatus>()
        };
    }

    private static bool RequiresReviewBeforeForwardProgress(ApplicationStatus current, ApplicationStatus next)
    {
        // Forward progress past interview requires an explicit review gate.
        return current == ApplicationStatus.Interview &&
               (next == ApplicationStatus.TechnicalTest || next == ApplicationStatus.Offer);
    }

    private IQueryable<Application> ApplyPagination(IQueryable<Application> query, int page, int pageSize)
    {
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<Application> ApplyFreeTextSearch(IQueryable<Application> query, string text)
    {
        return query
            .Include(a => a.Candidate)
                .ThenInclude(c => c.User)
            .Include(a => a.JobPosition)
            .Where(a => (a.Candidate.User != null && a.Candidate.User.FullName != null && a.Candidate.User.FullName.Contains(text)) ||
                        (a.Candidate.User != null && a.Candidate.User.Email != null && a.Candidate.User.Email.Contains(text)) ||
                        a.JobPosition.Title.Contains(text) ||
                        (a.Source != null && a.Source.Contains(text)));
    }

    private IQueryable<ApplicationResponse> ApplyMapping(IQueryable<Application> query)
    {
        return (from application in query
                join candidate in _db.Candidates on application.CandidateId equals candidate.Id
                join user in _db.Users on candidate.UserId equals user.Id
                join jobPosition in _db.JobPositions on application.JobPositionId equals jobPosition.Id
                select new ApplicationResponse
                {
                    Id = application.Id,
                    CandidateId = application.CandidateId,
                    CandidateUserId = user.Id,
                    CandidateName = user.FullName,
                    CandidateEmail = user.Email ?? string.Empty,
                    JobPositionId = application.JobPositionId,
                    JobPositionTitle = jobPosition.Title,
                    Status = Enum.Parse<ApplicationStatus>(application.Status),
                    Source = application.Source,
                    EducationLevel = application.EducationLevel,
                    RelevantExperienceYears = application.RelevantExperienceYears,
                    AppliedAt = application.AppliedAt,
                    AverageScore = (from review in _db.ApplicationReviews
                                    where review.ApplicationId == application.Id
                                    select (double?)review.Score).Average(),
                    ReviewCount = _db.ApplicationReviews.Count(r => r.ApplicationId == application.Id)
                });
    }

    private IQueryable<Application> ApplyFilters(IQueryable<Application> query, ApplicationFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (filters.JobPositionIds is { Count: > 0 })
        {
            query = query.Where(a => filters.JobPositionIds.Contains(a.JobPositionId));
        }

        if (filters.CandidateId is not null)
        {
            query = query.Where(a => a.CandidateId == filters.CandidateId);
        }

        if (filters.JobPositionId is not null)
        {
            query = query.Where(a => a.JobPositionId == filters.JobPositionId);
        }

        if (!string.IsNullOrWhiteSpace(filters.JobPositionTitle))
        {
            query = query.Where(a => a.JobPosition.Title.Contains(filters.JobPositionTitle));
        }

        if (filters.Status is not null)
        {
            query = query.Where(a => a.Status == filters.Status.ToString());
        }

        if (filters.Statuses is not null && filters.Statuses.Any())
        {
            var statusStrings = filters.Statuses.Select(s => s.ToString()).ToList();
            query = query.Where(a => statusStrings.Contains(a.Status));
        }

        if (!string.IsNullOrEmpty(filters.Source))
        {
            query = query.Where(a => a.Source != null && a.Source.Contains(filters.Source));
        }

        if (filters.AppliedAfter is not null)
        {
            query = query.Where(a => a.AppliedAt >= filters.AppliedAfter.Value.Date);
        }

        if (filters.AppliedBefore is not null)
        {
            query = query.Where(a => a.AppliedAt < filters.AppliedBefore.Value.Date.AddDays(1));
        }

        if (filters.MinAverageScore is not null)
        {
            query = query.Where(a => a.ApplicationReviews.Average(r => (double?)r.Score) >= filters.MinAverageScore);
        }

        if (filters.MaxAverageScore is not null)
        {
            query = query.Where(a => a.ApplicationReviews.Average(r => (double?)r.Score) <= filters.MaxAverageScore);
        }

        return query;
    }

    private IQueryable<Application> BuildFilteredQuery(BaseFilter<ApplicationFilter> filters)
    {
        var query = GetAllFromDatabase();

        if (!string.IsNullOrEmpty(filters.FreeTextSearch))
        {
            query = ApplyFreeTextSearch(query, filters.FreeTextSearch);
        }

        return ApplyFilters(query, filters.Filter);
    }

    private IQueryable<Application> GetAllFromDatabase()
    {
        return _db.Applications.AsQueryable();
    }

    private string? ResolveEducationLevel(int candidateId, string? educationLevelFromRequest)
    {
        if (!string.IsNullOrWhiteSpace(educationLevelFromRequest))
        {
            return educationLevelFromRequest.Trim();
        }

        var degrees = _db.CandidateEducations
            .Where(e => e.CandidateId == candidateId)
            .Select(e => e.Degree)
            .ToList();

        if (!degrees.Any())
        {
            return null;
        }

        return degrees
            .OrderByDescending(GetEducationRank)
            .ThenByDescending(d => d)
            .FirstOrDefault();
    }

    private static int GetEducationRank(string? degree)
    {
        return degree switch
        {
            "Доктор" => 5,
            "Магистър" => 4,
            "Бакалавър" => 3,
            "Професионален бакалавър" => 2,
            "Средно" => 1,
            _ => 0
        };
    }
}
