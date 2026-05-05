using HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for analyzing recruitment effectiveness and performance metrics.
/// Implements analytics algorithms for time-to-hire, source effectiveness, and conversion rates.
/// </summary>
public partial class AnalyticsService : IAnalyticsService
{
    private readonly HireMeDbContext _db;
    private readonly ILogger<AnalyticsService> _logger;

    /// <summary>
    /// Initializes a new instance of the AnalyticsService with database context and logger.
    /// </summary>
    /// <param name="db">The database context for data access.</param>
    /// <param name="logger">Logger for tracking operations and errors.</param>
    public AnalyticsService(HireMeDbContext db, ILogger<AnalyticsService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Calculates time-to-hire metrics for hired candidates grouped by job position.
    /// Implements the effectiveness analysis algorithm from thesis requirements.
    /// </summary>
    /// <param name="filter">Optional filter criteria for date ranges and job positions.</param>
    /// <returns>Queryable collection of time-to-hire statistics per job position.</returns>
    public IQueryable<TimeToHireResponse> GetTimeToHire(AnalyticsFilter? filter = null)
    {
        _logger.LogInformation("Calculating time-to-hire metrics with filter: {Filter}", filter);

        var hiredStatus = ApplicationStatus.Hired.ToString();

        var hiredApplications = ApplyAnalyticsFilters(
                _db.Applications
                    .AsNoTracking()
                    .Include(a => a.JobPosition)
                    .Include(a => a.Interviews)
                    .Include(a => a.ApplicationReviews)
                    .Where(a => a.Status == hiredStatus),
                filter)
            .ToList();

        var result = hiredApplications
            .GroupBy(a => new { a.JobPositionId, a.JobPosition.Title })
            .Select(g =>
            {
                var daysToHire = g
                    .Select(a => CalculateDaysBetween(a.AppliedAt, ResolveEffectiveCompletionDate(a)))
                    .ToList();

                return new TimeToHireResponse
                {
                    JobPositionId = g.Key.JobPositionId,
                    JobPositionTitle = g.Key.Title,
                    HiredCandidatesCount = g.Count(),
                    AverageDaysToHire = daysToHire.Any() ? Math.Round(daysToHire.Average(), 2) : 0,
                        MedianDaysToHire = daysToHire.Any() ? (int)Math.Round(CalculateMedian(daysToHire), 2) : 0,
                        MinDaysToHire = daysToHire.Any() ? (int)Math.Round(daysToHire.Min(), 2) : 0,
                        MaxDaysToHire = daysToHire.Any() ? (int)Math.Round(daysToHire.Max(), 2) : 0
                };
            })
            .AsQueryable();

        return result;
    }

    /// <summary>
    /// Analyzes effectiveness of different candidate sources (LinkedIn, Website, Referrals, etc.).
    /// Calculates conversion rates and quality metrics per source.
    /// </summary>
    /// <param name="filter">Optional filter criteria for date ranges and sources.</param>
    /// <returns>Queryable collection of source effectiveness metrics ordered by conversion rate.</returns>
    public IQueryable<SourceEffectivenessResponse> GetSourceEffectiveness(AnalyticsFilter? filter = null)
    {
        _logger.LogInformation("Calculating source effectiveness metrics with filter: {Filter}", filter);

        // Materialize first and aggregate in memory to avoid provider-specific translation issues.
        var filteredApplications = ApplyAnalyticsFilters(
                _db.Applications
                    .AsNoTracking()
                    .Include(a => a.ApplicationReviews),
                filter)
            .Where(a => !string.IsNullOrWhiteSpace(a.Source))
            .ToList();

        var result = filteredApplications
            .GroupBy(a => a.Source!)
            .Select(g =>
            {
                var totalApps = g.Count();
                var interviewed = g.Count(a =>
                    ParseApplicationStatus(a.Status) == ApplicationStatus.Interview ||
                    ParseApplicationStatus(a.Status) == ApplicationStatus.TechnicalTest ||
                    ParseApplicationStatus(a.Status) == ApplicationStatus.Offer ||
                    ParseApplicationStatus(a.Status) == ApplicationStatus.Hired);
                var offered = g.Count(a =>
                    ParseApplicationStatus(a.Status) == ApplicationStatus.Offer ||
                    ParseApplicationStatus(a.Status) == ApplicationStatus.Hired);
                var hired = g.Count(a => ParseApplicationStatus(a.Status) == ApplicationStatus.Hired);

                var allScores = g.SelectMany(a => a.ApplicationReviews).Select(r => (double)r.Score).ToList();
                var averageReviewScore = allScores.Any() ? allScores.Average() : 0;
                var conversionRate = totalApps > 0 ? (hired * 100.0 / totalApps) : 0;

                return new SourceEffectivenessResponse
                {
                    Source = g.Key,
                    TotalApplications = totalApps,
                    InterviewedCount = interviewed,
                    OfferedCount = offered,
                    HiredCount = hired,
                    InterviewRate = totalApps > 0 ? (interviewed * 100.0 / totalApps) : 0,
                    OfferRate = totalApps > 0 ? (offered * 100.0 / totalApps) : 0,
                    HireRate = totalApps > 0 ? (hired * 100.0 / totalApps) : 0,
                    AverageReviewScore = averageReviewScore,
                    ConversionRate = conversionRate
                };
            })
            .OrderByDescending(s => s.ConversionRate)
            .AsQueryable();

        return result;
    }

    public IQueryable<ConversionRateResponse> GetConversionRates(AnalyticsFilter? filter = null)
    {
        var query = ApplyAnalyticsFilters(_db.Applications.AsNoTracking(), filter);
        var applications = query.ToList();

        var statusTransitions = new Dictionary<ApplicationStatus, ApplicationStatus>
        {
            { ApplicationStatus.Applied, ApplicationStatus.Screening },
            { ApplicationStatus.Screening, ApplicationStatus.Interview },
            { ApplicationStatus.Interview, ApplicationStatus.TechnicalTest },
            { ApplicationStatus.TechnicalTest, ApplicationStatus.Offer },
            { ApplicationStatus.Offer, ApplicationStatus.Hired }
        };

        var results = new List<ConversionRateResponse>();

        foreach (var transition in statusTransitions)
        {
            var totalInFromStatus = applications.Count(a => ParseApplicationStatus(a.Status) == transition.Key);
            var convertedToNextStatus = applications.Count(a => ParseApplicationStatus(a.Status) == transition.Value);

            if (totalInFromStatus > 0)
            {
                results.Add(new ConversionRateResponse
                {
                    FromStatus = transition.Key,
                    ToStatus = transition.Value,
                    TotalCandidates = totalInFromStatus,
                    ConvertedCandidates = convertedToNextStatus,
                    ConversionRate = (convertedToNextStatus * 100.0 / totalInFromStatus),
                    AverageDaysInStage = Math.Round(CalculateAverageDaysInCurrentStage(applications, transition.Key), 2)
                });
            }
        }

        return results.AsQueryable();
    }

    public IQueryable<RecruiterPerformanceResponse> GetRecruiterPerformance(AnalyticsFilter? filter = null)
    {
        var jobQuery = _db.JobPositions.AsQueryable();

        if (filter?.StartDate is not null)
        {
            jobQuery = jobQuery.Where(jp => jp.CreatedAt >= filter.StartDate.Value.Date);
        }

        if (filter?.EndDate is not null)
        {
            jobQuery = jobQuery.Where(jp => jp.CreatedAt < filter.EndDate.Value.Date.AddDays(1));
        }

        if (filter?.CreatedBy is not null)
        {
            jobQuery = jobQuery.Where(jp => jp.CreatedBy == filter.CreatedBy);
        }

        var positions = jobQuery
            .AsNoTracking()
            .Include(jp => jp.CreatedByNavigation)
            .Include(jp => jp.Applications)
                .ThenInclude(a => a.Interviews)
            .Include(jp => jp.Applications)
                .ThenInclude(a => a.ApplicationReviews)
            .ToList();

        var result = positions
            .GroupBy(jp => new { jp.CreatedByNavigation.Id, jp.CreatedByNavigation.FullName })
            .Select(g =>
            {
                var recruiterApps = g.SelectMany(jp => jp.Applications).ToList();
                var hiredApps = recruiterApps.Where(a => a.Status == ApplicationStatus.Hired.ToString()).ToList();

                var totalPositions = g.Count();
                var closedPositions = g.Count(jp => !jp.IsOpen);
                var totalApps = recruiterApps.Count;
                var hiredCount = hiredApps.Count;

                return new RecruiterPerformanceResponse
                {
                    RecruiterId = g.Key.Id,
                    RecruiterName = g.Key.FullName,
                    TotalJobPositions = totalPositions,
                    ClosedPositions = closedPositions,
                    TotalApplications = totalApps,
                    HiredCandidates = hiredCount,
                    AverageTimeToHire = Math.Round(CalculateAverageDaysToHire(hiredApps), 2),
                    HireRate = totalApps > 0 ? (hiredCount * 100.0 / totalApps) : 0,
                    PositionFillRate = totalPositions > 0 ? (closedPositions * 100.0 / totalPositions) : 0
                };
            })
            .OrderByDescending(r => r.HiredCandidates)
            .AsQueryable();

        return result;
    }

    public IQueryable<ApplicationFunnelResponse> GetApplicationFunnel(AnalyticsFilter? filter = null)
    {
        var query = _db.Applications.AsQueryable();
        query = ApplyAnalyticsFilters(query, filter);

        var totalApplications = query.Count();

        if (totalApplications == 0)
        {
            return new List<ApplicationFunnelResponse>().AsQueryable();
        }

        var statusOrder = new List<ApplicationStatus>
        {
            ApplicationStatus.Applied,
            ApplicationStatus.Screening,
            ApplicationStatus.Interview,
            ApplicationStatus.TechnicalTest,
            ApplicationStatus.Offer,
            ApplicationStatus.Hired,
            ApplicationStatus.Rejected
        };

        var results = new List<ApplicationFunnelResponse>();
        int? previousCount = null;

        foreach (var status in statusOrder)
        {
            var statusValue = status.ToString();
            var count = query.Count(a => a.Status == statusValue);
            var percentage = (count * 100.0 / totalApplications);
            var dropOffRate = previousCount.HasValue && previousCount.Value > 0
                ? ((previousCount.Value - count) * 100.0 / previousCount.Value)
                : 0;

            results.Add(new ApplicationFunnelResponse
            {
                Status = status,
                Count = count,
                Percentage = Math.Round(percentage, 2),
                DropOffRate = Math.Round(dropOffRate, 2)
            });

            if (status != ApplicationStatus.Rejected)
            {
                previousCount = count;
            }
        }

        return results.AsQueryable();
    }

    public DashboardStatsResponse GetDashboardStats(AnalyticsFilter? filter = null)
    {
        var jobQuery = _db.JobPositions.AsQueryable();
        var appQuery = _db.Applications.AsQueryable();

        if (filter?.StartDate is not null)
        {
            jobQuery = jobQuery.Where(jp => jp.CreatedAt >= filter.StartDate.Value.Date);
            appQuery = appQuery.Where(a => a.AppliedAt >= filter.StartDate.Value.Date);
        }

        if (filter?.EndDate is not null)
        {
            jobQuery = jobQuery.Where(jp => jp.CreatedAt < filter.EndDate.Value.Date.AddDays(1));
            appQuery = appQuery.Where(a => a.AppliedAt < filter.EndDate.Value.Date.AddDays(1));
        }

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var hiredStatus = ApplicationStatus.Hired.ToString();
        var offerStatus = ApplicationStatus.Offer.ToString();

        var totalApplications = appQuery.Count();
        var hiredCount = appQuery.Count(a => a.Status == hiredStatus);
        var hiredApps = appQuery
            .AsNoTracking()
            .Where(a => a.Status == hiredStatus)
            .Include(a => a.Interviews)
            .Include(a => a.ApplicationReviews)
            .ToList();

        return new DashboardStatsResponse
        {
            TotalJobPositions = jobQuery.Count(),
            OpenJobPositions = jobQuery.Count(jp => jp.IsOpen),
            ClosedJobPositions = jobQuery.Count(jp => !jp.IsOpen),
            TotalApplications = totalApplications,
            NewApplicationsToday = appQuery.Count(a => a.AppliedAt >= today && a.AppliedAt < tomorrow),
            TotalCandidates = _db.Candidates.Count(),
            InterviewsScheduled = _db.Interviews.Count(i => i.CompletedAt == null && i.ScheduledAt > DateTime.Now),
            OffersExtended = appQuery.Count(a => a.Status == offerStatus),
            CandidatesHired = hiredCount,
            AverageTimeToHire = Math.Round(CalculateAverageDaysToHire(hiredApps), 2),
            OverallConversionRate = totalApplications > 0 ? (hiredCount * 100.0 / totalApplications) : 0
        };
    }

}
