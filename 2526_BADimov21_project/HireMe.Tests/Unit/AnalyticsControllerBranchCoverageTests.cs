using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Analytics;
using HireMe.DomainModel.DTOs.ResponseDTOs.Applications;
using HireMe.DomainModel.DTOs.ResponseDTOs.Interviews;
using HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Branch-focused tests for AnalyticsController role and error paths.
/// </summary>
public class AnalyticsControllerBranchCoverageTests
{
    [Fact]
    public void Dashboard_ShouldRedirectHome_WhenHrUserClaimMissing()
    {
        var controller = CreateController();
        SetUser(controller, null, "HR");

        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public void Dashboard_ShouldApplyCreatedByFilter_ForHrUser()
    {
        var analytics = new Mock<IAnalyticsService>();
        AnalyticsFilter? capturedFilter = null;

        analytics
            .Setup(x => x.GetDashboardStats(It.IsAny<AnalyticsFilter?>()))
            .Callback<AnalyticsFilter?>(f => capturedFilter = f)
            .Returns(new DashboardStatsResponse
            {
                TotalApplications = 1,
                TotalCandidates = 1,
                TotalJobPositions = 1,
                OpenJobPositions = 1
            });

        analytics
            .Setup(x => x.GetApplicationFunnel(It.IsAny<AnalyticsFilter?>()))
            .Returns(new List<ApplicationFunnelResponse>
            {
                new()
                {
                    Status = ApplicationStatus.Applied,
                    Count = 1,
                    Percentage = 100,
                    DropOffRate = 0
                }
            }.AsQueryable());

        var applicationService = new Mock<IApplicationService>();
        applicationService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<ApplicationFilter>>()))
            .Returns(new List<ApplicationResponse>
            {
                new()
                {
                    Id = 1,
                    JobPositionId = 10,
                    CandidateId = 1,
                    CandidateName = "Candidate",
                    CandidateEmail = "candidate@test.local",
                    JobPositionTitle = "Backend",
                    Status = ApplicationStatus.Applied,
                    AppliedAt = DateTime.UtcNow
                }
            }.AsQueryable());

        var interviewService = new Mock<IInterviewService>();
        interviewService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<InterviewFilter>>()))
            .Returns(Enumerable.Empty<InterviewResponse>().AsQueryable());

        var reviewService = new Mock<IReviewService>();
        var jobPositionService = new Mock<IJobPositionService>();
        jobPositionService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<JobPositionFilter>>()))
            .Returns(new List<JobPositionResponse>
            {
                new()
                {
                    Id = 10,
                    Title = "Backend",
                    CreatedBy = 2,
                    CreatedByName = "HR",
                    CreatedAt = DateTime.UtcNow,
                    IsOpen = true
                }
            }.AsQueryable());

        var controller = CreateController(
            analytics.Object,
            applicationService.Object,
            interviewService.Object,
            reviewService.Object,
            jobPositionService.Object);

        SetUser(controller, 2, "HR");

        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<DashboardViewModel>(view.Model);
        Assert.NotNull(capturedFilter);
        Assert.Equal(2, capturedFilter!.CreatedBy);
    }

    [Fact]
    public void Dashboard_ShouldRedirectHome_WhenHrUserIdIsNotInteger()
    {
        var controller = CreateController();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "not-int"),
            new(ClaimTypes.Role, "HR")
        };

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };

        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public void Dashboard_ShouldApplySearchTermToJobPositionFilter_WhenNoJobPositionId()
    {
        var analytics = new Mock<IAnalyticsService>();
        AnalyticsFilter? capturedFilter = null;

        analytics
            .Setup(x => x.GetDashboardStats(It.IsAny<AnalyticsFilter?>()))
            .Callback<AnalyticsFilter?>(f => capturedFilter = f)
            .Returns(new DashboardStatsResponse
            {
                TotalApplications = 1,
                TotalCandidates = 1,
                TotalJobPositions = 1,
                OpenJobPositions = 1
            });

        analytics
            .Setup(x => x.GetApplicationFunnel(It.IsAny<AnalyticsFilter?>()))
            .Returns(new List<ApplicationFunnelResponse>
            {
                new()
                {
                    Status = ApplicationStatus.Applied,
                    Count = 1,
                    Percentage = 100,
                    DropOffRate = 0
                }
            }.AsQueryable());

        analytics
            .Setup(x => x.GetSourceEffectiveness(It.IsAny<AnalyticsFilter?>()))
            .Returns(Enumerable.Empty<SourceEffectivenessResponse>().AsQueryable());

        var applicationService = new Mock<IApplicationService>();
        applicationService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<ApplicationFilter>>()))
            .Returns(Enumerable.Empty<ApplicationResponse>().AsQueryable());

        var interviewService = new Mock<IInterviewService>();
        interviewService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<InterviewFilter>>()))
            .Returns(Enumerable.Empty<InterviewResponse>().AsQueryable());

        var reviewService = new Mock<IReviewService>();

        BaseFilter<JobPositionFilter>? capturedJobPositionFilter = null;
        var jobPositionService = new Mock<IJobPositionService>();
        jobPositionService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<JobPositionFilter>>()))
            .Callback<BaseFilter<JobPositionFilter>>(f => capturedJobPositionFilter = f)
            .Returns(new List<JobPositionResponse>
            {
                new()
                {
                    Id = 55,
                    Title = "Backend Engineer",
                    CreatedBy = 2,
                    CreatedByName = "HR",
                    CreatedAt = DateTime.UtcNow,
                    IsOpen = true
                }
            }.AsQueryable());

        var controller = CreateController(
            analytics.Object,
            applicationService.Object,
            interviewService.Object,
            reviewService.Object,
            jobPositionService.Object);

        SetUser(controller, 1, "Admin");

        var result = controller.Dashboard(new AnalyticsFilterViewModel
        {
            SearchTerm = "Backend"
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<DashboardViewModel>(view.Model);
        Assert.NotNull(capturedJobPositionFilter);
        Assert.Equal("Backend", capturedJobPositionFilter!.FreeTextSearch);
        Assert.NotNull(capturedFilter);
        Assert.NotNull(capturedFilter!.JobPositionIds);
        Assert.Contains(55, capturedFilter.JobPositionIds!);
    }

    [Fact]
    public void Dashboard_ShouldRedirectHome_WhenServiceThrows()
    {
        var analytics = new Mock<IAnalyticsService>();
        analytics
            .Setup(x => x.GetDashboardStats(It.IsAny<AnalyticsFilter?>()))
            .Throws(new InvalidOperationException("fail"));

        var controller = CreateController(analyticsService: analytics.Object);
        SetUser(controller, 2, "Admin");

        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public void Dashboard_ShouldTranslateSourceLabels_ToBulgarian()
    {
        var analytics = new Mock<IAnalyticsService>();
        analytics
            .Setup(x => x.GetDashboardStats(It.IsAny<AnalyticsFilter?>()))
            .Returns(new DashboardStatsResponse
            {
                TotalApplications = 3,
                TotalCandidates = 3,
                TotalJobPositions = 1,
                OpenJobPositions = 1
            });

        analytics
            .Setup(x => x.GetApplicationFunnel(It.IsAny<AnalyticsFilter?>()))
            .Returns(new List<ApplicationFunnelResponse>
            {
                new()
                {
                    Status = ApplicationStatus.Applied,
                    Count = 3,
                    Percentage = 100,
                    DropOffRate = 0
                }
            }.AsQueryable());

        analytics
            .Setup(x => x.GetSourceEffectiveness(It.IsAny<AnalyticsFilter?>()))
            .Returns(new List<SourceEffectivenessResponse>
            {
                new() { Source = "Referral", TotalApplications = 1, HiredCount = 0, HireRate = 0, AverageReviewScore = 8.5, ConversionRate = 0 },
                new() { Source = "CareerSite", TotalApplications = 1, HiredCount = 0, HireRate = 0, AverageReviewScore = 8.7, ConversionRate = 0 },
                new() { Source = "LinkedIn", TotalApplications = 1, HiredCount = 1, HireRate = 100, AverageReviewScore = 9.0, ConversionRate = 100 }
            }.AsQueryable());

        var applicationService = new Mock<IApplicationService>();
        applicationService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<ApplicationFilter>>()))
            .Returns(Enumerable.Empty<ApplicationResponse>().AsQueryable());

        var interviewService = new Mock<IInterviewService>();
        interviewService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<InterviewFilter>>()))
            .Returns(Enumerable.Empty<InterviewResponse>().AsQueryable());

        var reviewService = new Mock<IReviewService>();

        var jobPositionService = new Mock<IJobPositionService>();
        jobPositionService
            .Setup(x => x.GetAll(It.IsAny<BaseFilter<JobPositionFilter>>()))
            .Returns(Enumerable.Empty<JobPositionResponse>().AsQueryable());

        var controller = CreateController(
            analytics.Object,
            applicationService.Object,
            interviewService.Object,
            reviewService.Object,
            jobPositionService.Object);

        SetUser(controller, 1, "Admin");

        var result = controller.Dashboard(new AnalyticsFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(view.Model);

        Assert.Contains(model.SourceEffectiveness, s => s.Source == "Препоръка");
        Assert.Contains(model.SourceEffectiveness, s => s.Source == "Сайт на компанията");
        Assert.Contains(model.SourceEffectiveness, s => s.Source == "LinkedIn");
    }

    private static AnalyticsController CreateController(
        IAnalyticsService? analyticsService = null,
        IApplicationService? applicationService = null,
        IInterviewService? interviewService = null,
        IReviewService? reviewService = null,
        IJobPositionService? jobPositionService = null)
    {
        analyticsService ??= Mock.Of<IAnalyticsService>();
        applicationService ??= Mock.Of<IApplicationService>();
        interviewService ??= Mock.Of<IInterviewService>();
        reviewService ??= Mock.Of<IReviewService>();
        jobPositionService ??= Mock.Of<IJobPositionService>();

        var controller = new AnalyticsController(
            analyticsService,
            applicationService,
            interviewService,
            reviewService,
            jobPositionService,
            NullLogger<AnalyticsController>.Instance)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        return controller;
    }

    private static void SetUser(Controller controller, int? userId, params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        }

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
