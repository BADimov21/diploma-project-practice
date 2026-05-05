using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;

namespace HireMe.BusinessLogic.Services;

public partial class AnalyticsService
{
    private static ApplicationStatus ParseApplicationStatus(string status)
    {
        // Stored statuses are persisted as strings, so convert them back to the enum boundary here.
        if (Enum.TryParse<ApplicationStatus>(status, out var parsedStatus))
        {
            return parsedStatus;
        }

        throw new InvalidOperationException($"Невалиден статус на кандидатура: {status}");
    }

    private IQueryable<Application> ApplyAnalyticsFilters(IQueryable<Application> query, AnalyticsFilter? filter)
    {
        if (filter is null)
        {
            return query;
        }

        if (filter.StartDate is not null)
        {
            query = query.Where(a => a.AppliedAt >= filter.StartDate.Value.Date);
        }

        if (filter.EndDate is not null)
        {
            query = query.Where(a => a.AppliedAt < filter.EndDate.Value.Date.AddDays(1));
        }

        if (filter.JobPositionIds is not null && filter.JobPositionIds.Any())
        {
            query = query.Where(a => filter.JobPositionIds.Contains(a.JobPositionId));
        }

        if (filter.Sources is not null && filter.Sources.Any())
        {
            query = query.Where(a => a.Source != null && filter.Sources.Contains(a.Source));
        }

        if (filter.Statuses is not null && filter.Statuses.Any())
        {
            // Keep status filtering enum-based even though the entity persists the raw string value.
            var statusValues = filter.Statuses
                .Select(s => s.ToString())
                .ToList();
            query = query.Where(a => statusValues.Contains(a.Status));
        }

        if (filter.OnlyHired == true)
        {
            var hiredStatus = ApplicationStatus.Hired.ToString();
            query = query.Where(a => a.Status == hiredStatus);
        }

        if (filter.OnlyRejected == true)
        {
            var rejectedStatus = ApplicationStatus.Rejected.ToString();
            query = query.Where(a => a.Status == rejectedStatus);
        }

        if (filter.CreatedBy is not null)
        {
            query = query.Where(a => a.JobPosition.CreatedBy == filter.CreatedBy);
        }

        return query;
    }

    private static double CalculateAverageDaysToHire(IEnumerable<Application> applications)
    {
        var days = applications
            .Select(a => CalculateDaysBetween(a.AppliedAt, ResolveEffectiveCompletionDate(a)))
            .ToList();

        return days.Any() ? days.Average() : 0;
    }

    private static double CalculateAverageDaysInCurrentStage(IEnumerable<Application> applications, ApplicationStatus status)
    {
        var now = DateTime.Now;
        var days = applications
            .Where(a => ParseApplicationStatus(a.Status) == status)
            .Select(a => CalculateDaysBetween(a.AppliedAt, now))
            .ToList();

        return days.Any() ? days.Average() : 0;
    }

    private static DateTime ResolveEffectiveCompletionDate(Application application)
    {
        // Use the earliest completion-like milestone so time-to-hire reflects the first completed end state.
        var lastInterviewCompletion = application.Interviews
            .Where(i => i.CompletedAt.HasValue)
            .Select(i => i.CompletedAt!.Value)
            .DefaultIfEmpty(application.AppliedAt)
            .Max();

        var lastReviewDate = application.ApplicationReviews
            .Select(r => r.ReviewedAt)
            .DefaultIfEmpty(application.AppliedAt)
            .Max();

        var effectiveDate = new[] { lastInterviewCompletion, lastReviewDate, DateTime.Now }
            .Where(d => d >= application.AppliedAt)
            .Min();

        return effectiveDate;
    }

    private static double CalculateDaysBetween(DateTime start, DateTime end)
    {
        return Math.Max(0, (end - start).TotalDays);
    }

    private static double CalculateMedian(List<double> values)
    {
        // Median is used instead of average when a few long-tail hires would skew the metric.
        if (!values.Any())
        {
            return 0;
        }

        var ordered = values.OrderBy(v => v).ToList();
        var mid = ordered.Count / 2;

        if (ordered.Count % 2 == 0)
        {
            return (ordered[mid - 1] + ordered[mid]) / 2.0;
        }

        return ordered[mid];
    }
}
