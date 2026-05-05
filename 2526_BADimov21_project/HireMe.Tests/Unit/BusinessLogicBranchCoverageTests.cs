using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;
using HireMe.DomainModel.DTOs.RequestDTOs.Reviews;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Branch-coverage tests for remaining business-logic paths using AAA pattern.
/// </summary>
public class BusinessLogicBranchCoverageTests
{
    /// <summary>
    /// Verifies CurrentUserService.GetUserAsync returns user when authenticated.
    /// </summary>
    [Fact]
    public async Task CurrentUserService_GetUserAsync_ShouldReturnUser_WhenAuthenticated()
    {
        // Arrange
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "42")
        }, "TestAuth");

        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };

        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        userManager.Setup(m => m.FindByIdAsync("42")).ReturnsAsync(new ApplicationUser
        {
            Id = 42,
            Email = "u@test.local",
            FullName = "Current User"
        });

        var service = new CurrentUserService(accessor, userManager.Object);

        // Act
        var user = await service.GetUserAsync();

        // Assert
        Assert.NotNull(user);
        Assert.Equal(42, user!.Id);
    }

    /// <summary>
    /// Verifies review service returns false for missing entities and supports free text filter.
    /// </summary>
    [Fact]
    public void ReviewService_ShouldHandleMissingEntities_AndFreeTextSearch()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview);

        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Excellent communication",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new ReviewService(db, new FakeCurrentUserService { UserId = 2 });

        // Act
        var missingDelete = service.Delete(999);
        var missingEdit = service.Edit(999, new UpdateReviewRequest { Score = 5, Comment = "x" });
        var searched = service.GetAll(new BaseFilter<ReviewFilter>
        {
            FreeTextSearch = "Excellent",
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.False(missingDelete);
        Assert.False(missingEdit);
        Assert.Single(searched);
    }

    /// <summary>
    /// Verifies job position service not-found branches and additional filters.
    /// </summary>
    [Fact]
    public void JobPositionService_ShouldCoverNotFoundAndDateFilters()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        position.ClosedAt = DateTime.UtcNow;
        position.IsOpen = false;
        db.SaveChanges();

        var service = new JobPositionService(db, new FakeCurrentUserService { UserId = 2 });

        // Act
        var notFoundEdit = service.Edit(999, new HireMe.DomainModel.DTOs.RequestDTOs.JobPositions.UpdateJobPositionRequest { Title = "x" });
        var notFoundArchive = service.Archive(999, new ArchiveJobPositionRequest());
        var notFoundDelete = service.Delete(999);

        var filtered = service.GetAll(new BaseFilter<JobPositionFilter>
        {
            Filter = new JobPositionFilter
            {
                CreatedBy = 2,
                CreatedByName = "HR",
                ClosedAfter = DateTime.UtcNow.AddDays(-5),
                ClosedBefore = DateTime.UtcNow.AddDays(1)
            },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.False(notFoundEdit);
        Assert.False(notFoundArchive);
        Assert.False(notFoundDelete);
        Assert.Single(filtered);
    }

    /// <summary>
    /// Verifies candidate service handles not-found branch methods.
    /// </summary>
    [Fact]
    public void CandidateService_ShouldReturnFalse_ForMissingEducationAndCv()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act
        var editEducation = service.EditEducation(new HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation.UpdateCandidateEducationRequest
        {
            Id = 888,
            Degree = "Master"
        });
        var deleteEducation = service.DeleteEducation(777);
        var cv = service.GetCVData(999);

        // Assert
        Assert.False(editEducation);
        Assert.False(deleteEducation);
        Assert.Null(cv.Data);
        Assert.Null(cv.FileName);
        Assert.Null(cv.ContentType);
    }
}
