using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Integration;

/// <summary>
/// Integration tests validating cross-service workflows and database persistence.
/// Tests ensure that multiple services work together correctly when managing complete application lifecycles.
/// </summary>
/// <remarks>
/// These tests verify:
/// - Application creation through ApplicationService
/// - Interview scheduling and completion
/// - Review creation through ReviewService on completed interviews
/// - Application statistics (review count, average score) are correctly calculated
/// - Data persists and is queryable across service boundaries
/// </remarks>
public class ApiIntegrationTests
{
    /// <summary>
    /// Verifies complete application workflow: create application → complete interview → add review.
    /// </summary>
    /// <remarks>
    /// This test validates the primary business workflow:
    /// 1. ApplicationService.Add creates application in Applied status
    /// 2. Interview is scheduled and marked as completed
    /// 3. ReviewService.Add creates review (requires completed interview)
    /// 4. Application statistics are recalculated:
    ///    - ReviewCount increases to 1
    ///    - AverageScore is calculated from all reviews
    /// 
    /// This is a critical cross-service integration test ensuring workflow correctness.
    /// </remarks>
    [Fact]
    public void ApplicationAndReview_ShouldPersistAndBeQueryableThroughServices()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };

        var applicationService = new ApplicationService(db, NullLogger<ApplicationService>.Instance);
        var reviewService = new ReviewService(db, currentUser);

        var appId = applicationService.Add(new CreateApplicationRequest
        {
            CandidateId = candidate.Id,
            JobPositionId = jobPosition.Id,
            Source = "Portal"
        });

        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = appId,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-1),
            CompletedAt = DateTime.UtcNow,
            Notes = "Completed for integration review"
        });
        db.SaveChanges();

        var reviewId = reviewService.Add(new HireMe.DomainModel.DTOs.RequestDTOs.Reviews.CreateReviewRequest
        {
            ApplicationId = appId,
            Score = 8,
            Comment = "Strong candidate"
        });

        var loaded = applicationService.Get(appId).Single();

        Assert.True(reviewId > 0);
        Assert.Equal(ApplicationStatus.Applied, loaded.Status);
        Assert.Equal(1, loaded.ReviewCount);
        Assert.Equal(8, loaded.AverageScore);
    }

    /// <summary>
    /// Verifies ApplicationsController.Index renders correct view with candidate applications.
    /// </summary>
    /// <remarks>
    /// This test validates the controller layer integration:
    /// 1. Controller is instantiated with all required services
    /// 2. HTTP context with user claims is properly set up
    /// 3. Index action is called with filter parameters
    /// 4. View is rendered with correct ViewModel
    /// 5. Model contains:
    ///    - CurrentUserRole (from claims principal)
    ///    - Applications list filtered for current user
    ///    - Each application contains all required display data (Source, etc.)
    /// 
    /// This tests the flow from controller through services to view rendering.
    /// </remarks>
    [Fact]
    public void ApplicationsController_Index_ShouldReturnCandidateApplications()
    {
        // Arrange: Set up database with application data
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Applied, "Referral");

        // Create current user service
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };

        // Instantiate controller with all required services
        var controller = new ApplicationsController(
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new JobPositionService(db, currentUser),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new NotificationService(NullLogger<NotificationService>.Instance),
            new ReviewService(db, currentUser),
            new InterviewService(db),
            NullLogger<ApplicationsController>.Instance);

        // Set up HTTP context with user identity and role
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "Candidate")
        }, "TestAuth"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };

        // Act: Call Index action
        var result = controller.Index(new ApplicationFilterViewModel());

        // Assert: View should be returned with correct model
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ApplicationsIndexViewModel>(view.Model);

        Assert.Equal("Candidate", model.CurrentUserRole);  // Role should come from claims
        Assert.Single(model.Applications);  // Should have one application
        Assert.Equal("Referral", model.Applications[0].Source);  // Source should be "Referral"
    }
}
