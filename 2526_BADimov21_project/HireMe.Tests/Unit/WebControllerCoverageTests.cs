using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Broad MVC controller coverage tests to increase whole-application execution paths.
/// </summary>
public class WebControllerCoverageTests
{
    [Fact]
    public void SkillsController_Index_ShouldReturnSkillsViewModel()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var skillService = new SkillService(db);
        var controller = new SkillsController(skillService, NullLogger<SkillsController>.Instance);

        // Act
        var result = controller.Index(new SkillFilterViewModel());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SkillsIndexViewModel>(view.Model);
        Assert.True(model.TotalCount >= 1);
    }

    [Fact]
    public void JobPositionsController_Index_ShouldReturnPagedResult()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new JobPositionsController(
            new JobPositionService(db, currentUser),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);

        SetUser(controller, 2, "Admin");

        // Act
        var result = controller.Index(new JobPositionFilterViewModel(), 1, 10);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<JobPositionIndexViewModel>(view.Model);
        Assert.True(model.Pagination.TotalItems >= 1);
    }

    [Fact]
    public void JobPositionsController_Details_ShouldLoadRanking_ForAdmin()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, skill) = TestDataSeeder.SeedBasicGraph(db);

        db.JobPositionSkills.Add(new JobPositionSkill
        {
            JobPositionId = position.Id,
            SkillId = skill.Id,
            IsRequired = true,
            Weight = 1
        });
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-2)
        });
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        db.SaveChanges();

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new JobPositionsController(
            new JobPositionService(db, currentUser),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);

        SetUser(controller, 2, "Admin");

        // Act
        var result = controller.Details(position.Id);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<JobPositionDetailsViewModel>(view.Model);
        Assert.NotNull(model.RankedCandidates);
    }

    [Fact]
    public void CandidatesController_Index_ShouldReturnCandidates_ForHr()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new CandidatesController(
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new SkillService(db),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new InterviewService(db),
            new JobPositionService(db, currentUser),
            NullLogger<CandidatesController>.Instance);

        SetUser(controller, 2, "HR");

        // Act
        var result = controller.Index(new CandidateFilterViewModel(), 1);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<CandidateIndexViewModel>>(view.Model);
        Assert.Single(model);
    }

    [Fact]
    public void CandidatesController_Details_ShouldReturnView_WhenCandidateExists()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new CandidatesController(
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new SkillService(db),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new InterviewService(db),
            new JobPositionService(db, currentUser),
            NullLogger<CandidatesController>.Instance);

        SetUser(controller, 2, "Admin");

        // Act
        var result = controller.Details(candidate.Id);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CandidateDetailsViewModel>(view.Model);
        Assert.Equal(candidate.Id, model.Id);
    }

    [Fact]
    public void ApplicationsController_Index_ShouldReturnHrViewModel()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Referral");

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new ApplicationsController(
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new JobPositionService(db, currentUser),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new NotificationService(NullLogger<NotificationService>.Instance),
            new ReviewService(db, currentUser),
            new InterviewService(db),
            NullLogger<ApplicationsController>.Instance);

        SetUser(controller, 2, "HR");

        // Act
        var result = controller.Index(new ApplicationFilterViewModel());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ApplicationsIndexViewModel>(view.Model);
        Assert.Equal("HR", model.CurrentUserRole);
        Assert.Single(model.Applications);
    }

    [Fact]
    public void InterviewsController_Index_ShouldReturnHrViewModel()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");

        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Initial interview"
        });
        db.SaveChanges();

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new InterviewsController(
            new InterviewService(db),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new JobPositionService(db, currentUser),
            MockIdentityFactory.CreateUserManagerMock().Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            NullLogger<InterviewsController>.Instance);

        SetUser(controller, 2, "HR");

        // Act
        var result = controller.Index(new InterviewFilterViewModel());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InterviewsIndexViewModel>(view.Model);
        Assert.Equal("HR", model.CurrentUserRole);
        Assert.Single(model.Interviews);
    }

    [Fact]
    public void ReviewsController_Index_ShouldReturnHrViewModel()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");

        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 9,
            Comment = "Strong profile",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new ReviewsController(
            new ReviewService(db, currentUser),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new JobPositionService(db, currentUser),
            MockIdentityFactory.CreateUserManagerMock().Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            NullLogger<ReviewsController>.Instance);

        SetUser(controller, 2, "HR");

        // Act
        var result = controller.Index(new ReviewFilterViewModel());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ReviewsIndexViewModel>(view.Model);
        Assert.Equal("HR", model.CurrentUserRole);
        Assert.Single(model.Reviews);
    }

    [Fact]
    public void AnalyticsController_Dashboard_ShouldReturnDashboardModel_ForAdmin()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");

        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(2),
            Notes = "Schedule"
        });
        db.SaveChanges();

        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        var controller = new AnalyticsController(
            new AnalyticsService(db, NullLogger<AnalyticsService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new InterviewService(db),
            new ReviewService(db, currentUser),
            new JobPositionService(db, currentUser),
            NullLogger<AnalyticsController>.Instance);

        SetUser(controller, 2, "Admin");

        // Act
        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(view.Model);
        Assert.Equal("Admin", model.CurrentUserRole);
    }

    [Fact]
    public void ErrorController_Index_ShouldReturnSpecificView_For404()
    {
        // Arrange
        var controller = new ErrorController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        // Act
        var result = controller.Index(404);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("NotFound", view.ViewName);
    }

    [Fact]
    public void HomeController_Privacy_ShouldReturnView()
    {
        // Arrange
        var controller = new HomeController(MockIdentityFactory.CreateUserManagerMock().Object);

        // Act
        var result = controller.Privacy();

        // Assert
        Assert.IsType<ViewResult>(result);
    }

    private static void SetUser(Controller controller, int userId, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }
}
