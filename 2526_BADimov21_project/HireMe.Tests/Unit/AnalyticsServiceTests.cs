using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="AnalyticsService"/> using the Arrange-Act-Assert pattern.
/// Tests validate analytics calculations including funnels, conversion rates, and dashboard metrics.
/// </summary>
/// <remarks>
/// These tests verify key analytics functionality:
/// - Application funnel shows count of applications at each stage (Applied, Screening, Interview, Offer, Hired)
/// - Conversion rates calculate transition percentages between stages
/// - Dashboard stats aggregate key metrics (total applications, candidates hired, conversion rates)
/// - All calculations include business logic for accurate recruiting metrics
/// 
/// Analytics are critical for recruiting team to understand hiring pipeline efficiency.
/// </remarks>
public class AnalyticsServiceTests
{
    /// <summary>
    /// Verifies funnel generation produces expected stage counts.
    /// </summary>
    /// <remarks>
    /// The application funnel shows how many candidates are at each stage:
    /// - Applied: Initial stage (highest volume)
    /// - Screening: Pre-interview screening
    /// - Interview: Active interviewing
    /// - Offer: Top candidates with offers
    /// - Hired: Final offers accepted
    /// 
    /// This test verifies funnel data is correctly aggregated by status.
    /// </remarks>
    [Fact]
    public void GetApplicationFunnel_ShouldReturnStageCounts()
    {
        // Arrange: Create applications in different stages
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        // Create applications at different funnel stages
        db.Applications.AddRange(
            new Application { Id = 1, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Applied.ToString(), AppliedAt = DateTime.UtcNow },
            new Application { Id = 2, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Screening.ToString(), AppliedAt = DateTime.UtcNow },
            new Application { Id = 3, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Hired.ToString(), AppliedAt = DateTime.UtcNow });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act: Get funnel data
        var funnel = service.GetApplicationFunnel().ToList();

        // Assert: Funnel should show counts at each stage
        Assert.NotEmpty(funnel);
        Assert.Equal(1, funnel.Single(f => f.Status == ApplicationStatus.Applied).Count);  // 1 in Applied
        Assert.Equal(1, funnel.Single(f => f.Status == ApplicationStatus.Hired).Count);  // 1 in Hired
    }

    /// <summary>
    /// Verifies conversion-rate analytics returns expected stage transitions.
    /// </summary>
    /// <remarks>
    /// Conversion rates measure what percentage of candidates advance from one stage to the next:
    /// - Applied → Screening conversion
    /// - Screening → Interview conversion
    /// - Later stages toward Hired
    /// 
    /// These metrics help evaluate recruiting efficiency and bottlenecks.
    /// </remarks>
    [Fact]
    public void GetConversionRates_ShouldReturnCalculatedTransitions()
    {
        // Arrange: Create applications representing stage transitions
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        // Create applications at different stages to show progression
        db.Applications.AddRange(
            new Application { Id = 1, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Applied.ToString(), AppliedAt = DateTime.UtcNow },
            new Application { Id = 2, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Screening.ToString(), AppliedAt = DateTime.UtcNow },
            new Application { Id = 3, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Hired.ToString(), AppliedAt = DateTime.UtcNow });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act: Get conversion rate data
        var result = service.GetConversionRates().ToList();

        // Assert: Should include Applied→Screening transition
        Assert.NotEmpty(result);
        Assert.Contains(result, r => r.FromStatus == ApplicationStatus.Applied && r.ToStatus == ApplicationStatus.Screening);
    }

    /// <summary>
    /// Verifies dashboard stats contain expected aggregate values.
    /// </summary>
    /// <remarks>
    /// Dashboard stats provide high-level recruiting metrics:
    /// - Total job positions available
    /// - Total application count
    /// - Candidates hired count
    /// - Overall conversion rate (percentage from Applied to Hired)
    /// 
    /// These metrics are shown on the HR/Admin dashboard for pipeline overview.
    /// </remarks>
    [Fact]
    public void GetDashboardStats_ShouldReturnAggregatedMetrics()
    {
        // Arrange: Create applications with mixed statuses
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        // Add applications: 1 Offer, 1 Hired
        db.Applications.AddRange(
            new Application { Id = 1, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Offer.ToString(), AppliedAt = DateTime.UtcNow },
            new Application { Id = 2, CandidateId = candidate.Id, JobPositionId = position.Id, Status = ApplicationStatus.Hired.ToString(), AppliedAt = DateTime.UtcNow });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act: Get dashboard stats
        var stats = service.GetDashboardStats(new AnalyticsFilter());

        // Assert: Stats should show aggregated metrics
        Assert.True(stats.TotalJobPositions >= 1);  // At least 1 job position
        Assert.Equal(2, stats.TotalApplications);  // 2 applications total
        Assert.Equal(1, stats.CandidatesHired);  // 1 hired candidate
        Assert.True(stats.OverallConversionRate > 0);  // Some hire rate exists
    }
}
