using HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;
using HireMe.DomainModel.Filters;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Service for generating recruitment analytics and performance metrics.
/// Provides time-to-hire, source effectiveness, conversion rates, and funnel analysis.
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Calculates time-to-hire metrics for job positions
    /// </summary>
    IQueryable<TimeToHireResponse> GetTimeToHire(AnalyticsFilter? filter = null);

    /// <summary>
    /// Analyzes effectiveness of different application sources
    /// </summary>
    IQueryable<SourceEffectivenessResponse> GetSourceEffectiveness(AnalyticsFilter? filter = null);

    /// <summary>
    /// Calculates conversion rates between application stages
    /// </summary>
    IQueryable<ConversionRateResponse> GetConversionRates(AnalyticsFilter? filter = null);

    /// <summary>
    /// Analyzes recruiter performance metrics
    /// </summary>
    IQueryable<RecruiterPerformanceResponse> GetRecruiterPerformance(AnalyticsFilter? filter = null);

    /// <summary>
    /// Shows application funnel with candidates at each stage
    /// </summary>
    IQueryable<ApplicationFunnelResponse> GetApplicationFunnel(AnalyticsFilter? filter = null);

    /// <summary>
    /// Gets overall recruitment dashboard statistics
    /// </summary>
    DashboardStatsResponse GetDashboardStats(AnalyticsFilter? filter = null);
}
