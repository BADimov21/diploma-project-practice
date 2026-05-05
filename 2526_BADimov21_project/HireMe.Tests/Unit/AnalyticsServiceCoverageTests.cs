using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Coverage-focused tests for analytics service methods and filter branches.
/// </summary>
public class AnalyticsServiceCoverageTests
{
    /// <summary>
    /// Verifies methods that build analytics queryables are invokable with filters.
    /// </summary>
    [Fact]
    public void QueryBuildingMethods_ShouldReturnQueryable()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        db.Applications.Add(new Application
        {
            Id = 1,
            CandidateId = candidate.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Hired.ToString(),
            Source = "Portal",
            AppliedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);
        var filter = new AnalyticsFilter
        {
            StartDate = DateTime.UtcNow.AddDays(-30),
            EndDate = DateTime.UtcNow.AddDays(1),
            JobPositionIds = new List<int> { position.Id },
            Sources = new List<string> { "Portal" },
            Statuses = new List<ApplicationStatus> { ApplicationStatus.Hired },
            CreatedBy = position.CreatedBy,
            OnlyHired = true,
            OnlyRejected = false
        };

        // Act
        var timeToHire = service.GetTimeToHire(filter);
        var sourceEffectiveness = service.GetSourceEffectiveness(filter);
        var recruiterPerformance = service.GetRecruiterPerformance(filter);

        // Assert
        Assert.NotNull(timeToHire);
        Assert.NotNull(sourceEffectiveness);
        Assert.NotNull(recruiterPerformance);
    }

    /// <summary>
    /// Verifies empty dataset path in application funnel.
    /// </summary>
    [Fact]
    public void GetApplicationFunnel_ShouldReturnEmpty_WhenNoApplications()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act
        var result = service.GetApplicationFunnel().ToList();

        // Assert
        Assert.Empty(result);
    }
}
