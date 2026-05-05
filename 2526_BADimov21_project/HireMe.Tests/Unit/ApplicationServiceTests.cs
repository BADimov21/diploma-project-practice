using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="ApplicationService"/> using the Arrange-Act-Assert pattern.
/// Tests cover application creation, status transitions, and validation.
/// </summary>
/// <remarks>
/// These tests validate application workflow and state management:
/// - Applications start in "Applied" status when created
/// - Status transitions follow a valid workflow (Applied → Screening → Interview → Offer → Hired)
/// - Invalid transitions are rejected (cannot go directly from Applied to Offer)
/// - Application data (source, creation date) is persisted correctly
/// - Filtering by status works as expected
/// 
/// Status state machine is enforced at the service layer to prevent invalid states.
/// </remarks>
public class ApplicationServiceTests
{
    /// <summary>
    /// Verifies adding an application assigns the initial Applied status.
    /// </summary>
    /// <remarks>
    /// When a new application is created:
    /// 1. Initial status is always "Applied"
    /// 2. Source (LinkedIn, Referral, etc.) is preserved
    /// 3. Creation timestamp is set
    /// 4. Application is persisted and queryable
    /// </remarks>
    [Fact]
    public void Add_ShouldCreateApplicationWithAppliedStatus()
    {
        // Arrange: Prepare candidate and job position
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act: Create new application
        var createdId = service.Add(new CreateApplicationRequest
        {
            CandidateId = candidate.Id,
            JobPositionId = jobPosition.Id,
            Source = "LinkedIn"
        });

        // Assert: Application should have Applied status and source preserved
        var created = db.Applications.Single(a => a.Id == createdId);
        Assert.Equal(ApplicationStatus.Applied.ToString(), created.Status);  // Status should be "Applied"
        Assert.Equal("LinkedIn", created.Source);  // Source should be preserved
    }

    /// <summary>
    /// Verifies valid status transition from Applied to Screening.
    /// </summary>
    /// <remarks>
    /// State machine allows: Applied → Screening (valid progression in hiring workflow).
    /// This test ensures the status can be advanced through valid transitions.
    /// </remarks>
    [Fact]
    public void UpdateStatus_ShouldAllowValidTransition_AppliedToScreening()
    {
        // Arrange: Create application in Applied status
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Applied);

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act: Transition from Applied to Screening
        var updated = service.UpdateStatus(app.Id, new UpdateApplicationStatusRequest
        {
            Status = ApplicationStatus.Screening
        });

        // Assert: Status transition should succeed
        Assert.True(updated);  // Should return true on successful transition
        Assert.Equal(ApplicationStatus.Screening.ToString(), db.Applications.Single(a => a.Id == app.Id).Status);
    }

    /// <summary>
    /// Verifies invalid transition from Applied to Offer throws an exception.
    /// </summary>
    /// <remarks>
    /// State machine prevents: Applied → Offer (must go through Screening and Interview first).
    /// This test ensures business rule enforcement - invalid transitions throw exceptions.
    /// </remarks>
    [Fact]
    public void UpdateStatus_ShouldThrowForInvalidTransition_AppliedToOffer()
    {
        // Arrange: Create application in Applied status
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Applied);

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act & Assert: Try to transition directly to Offer (should throw)
        Assert.Throws<InvalidOperationException>(() =>
            service.UpdateStatus(app.Id, new UpdateApplicationStatusRequest
            {
                Status = ApplicationStatus.Offer  // Invalid: skips Screening and Interview
            }));
    }

    /// <summary>
    /// Verifies free text filter returns matching applications.
    /// </summary>
    /// <remarks>
    /// Tests search functionality across application properties:
    /// - Source field (LinkedIn, Referral, etc.)
    /// - Candidate information
    /// - Other searchable fields
    /// </remarks>
    [Fact]
    public void GetAll_ShouldFilterByFreeTextSearch()
    {
        // Arrange: Create application with specific source
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Applied, "Referral");

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act: Search for "Referral"
        var result = service.GetAll(new BaseFilter<ApplicationFilter>
        {
            FreeTextSearch = "Referral",  // Free text search term
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert: Should find the application with matching source
        Assert.Single(result);
        Assert.Equal("Referral", result[0].Source);
    }

    /// <summary>
    /// Verifies delete operation returns false when application does not exist.
    /// </summary>
    /// <remarks>
    /// This test validates error handling for edge cases:
    /// - Attempting to delete non-existent application should return false
    /// - Should not throw, allowing graceful handling
    /// </remarks>
    [Fact]
    public void Delete_ShouldReturnFalse_WhenApplicationMissing()
    {
        // Arrange: Create empty database
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act: Try to delete non-existent application
        var deleted = service.Delete(999);

        // Assert: Should return false, not throw
        Assert.False(deleted);
    }

    /// <summary>
    /// Verifies multi-criteria filtering by status list and score bounds.
    /// </summary>
    [Fact]
    public void GetAll_ShouldApplyAdvancedFilters()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new HireMe.Persistence.Data.Entities.ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 8,
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act
        var result = service.GetAll(new BaseFilter<ApplicationFilter>
        {
            Filter = new ApplicationFilter
            {
                JobPositionId = jobPosition.Id,
                CandidateId = candidate.Id,
                Source = "Port",
                Statuses = new List<ApplicationStatus> { ApplicationStatus.Screening, ApplicationStatus.Interview },
                AppliedAfter = DateTime.UtcNow.AddDays(-7),
                AppliedBefore = DateTime.UtcNow.AddDays(1),
                MinAverageScore = 7,
                MaxAverageScore = 9
            },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal(app.Id, result[0].Id);
    }

    /// <summary>
    /// Verifies valid backward transition from TechnicalTest to Interview.
    /// </summary>
    [Fact]
    public void UpdateStatus_ShouldAllowValidTransition_TechnicalTestToInterview()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.TechnicalTest);

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act
        var updated = service.UpdateStatus(app.Id, new UpdateApplicationStatusRequest
        {
            Status = ApplicationStatus.Interview
        });

        // Assert
        Assert.True(updated);
        Assert.Equal(ApplicationStatus.Interview.ToString(), db.Applications.Single(a => a.Id == app.Id).Status);
    }

    /// <summary>
    /// Verifies terminal status does not allow further transitions.
    /// </summary>
    [Fact]
    public void UpdateStatus_ShouldThrowForInvalidTransition_HiredToRejected()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Hired);

        var service = new ApplicationService(db, NullLogger<ApplicationService>.Instance);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            service.UpdateStatus(app.Id, new UpdateApplicationStatusRequest
            {
                Status = ApplicationStatus.Rejected
            }));
    }
}
