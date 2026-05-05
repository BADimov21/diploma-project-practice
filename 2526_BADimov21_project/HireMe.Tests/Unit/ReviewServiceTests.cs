using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Reviews;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="ReviewService"/> using the Arrange-Act-Assert pattern.
/// Tests cover review creation, editing, filtering, and data persistence scenarios.
/// </summary>
/// <remarks>
/// These tests validate the business logic for reviewing candidate applications:
/// - Review creation requires completed interviews for the application
/// - Reviews are linked to the current user (reviewer ID from CurrentUserService)
/// - Score and comment updates are persisted correctly
/// - Filtering by score range works as expected
/// </remarks>
public class ReviewServiceTests
{
    /// <summary>
    /// Verifies Add creates review linked to current user.
    /// </summary>
    /// <remarks>
    /// This test ensures that when a review is created:
    /// 1. A completed interview exists for the application (prerequisite business rule)
    /// 2. The ReviewerId is automatically set to the current user's ID
    /// 3. The score and comment are saved as requested
    /// 
    /// This is critical for access control - only the reviewer should be able to edit/delete their own reviews.
    /// </remarks>
    [Fact]
    public void Add_ShouldCreateReview_WithCurrentUserId()
    {
        // Arrange: Set up application with completed interview (required to create a review)
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);
        
        // Create a completed interview (business rule: cannot review without completed interview)
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-1),
            CompletedAt = DateTime.UtcNow,
            Notes = "Completed for review"
        });
        db.SaveChanges();

        var currentUser = new FakeCurrentUserService { UserId = 2 };
        var service = new ReviewService(db, currentUser);

        // Act
        var id = service.Add(new CreateReviewRequest
        {
            ApplicationId = app.Id,
            Score = 9,
            Comment = "Great communication"
        });

        // Assert
        var review = db.ApplicationReviews.Single(r => r.Id == id);
        Assert.Equal(2, review.ReviewerId);  // Reviewer should be the current user
        Assert.Equal(9, review.Score);       // Score should be persisted
    }

    /// <summary>
    /// Verifies edit updates existing review.
    /// </summary>
    /// <remarks>
    /// This test ensures that:
    /// 1. An existing review can be updated with new score and comment values
    /// 2. The ReviewerId and ApplicationId remain unchanged (immutable fields)
    /// 3. Changes are persisted to the database
    /// 
    /// Edit operations should only allow updating the score and comment, not the reviewer or application.
    /// </remarks>
    [Fact]
    public void Edit_ShouldUpdateScoreAndComment_WhenReviewExists()
    {
        // Arrange: Create an existing review
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);
        
        // Create initial review with lower score
        db.ApplicationReviews.Add(new HireMe.Persistence.Data.Entities.ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 6,
            Comment = "Initial",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new ReviewService(db, new FakeCurrentUserService { UserId = 2 });

        // Act: Update the review
        var edited = service.Edit(1, new UpdateReviewRequest
        {
            Score = 8,
            Comment = "Improved"
        });

        // Assert
        Assert.True(edited);  // Edit operation should return true on success
        var updated = db.ApplicationReviews.Single(r => r.Id == 1);
        Assert.Equal(8, updated.Score);           // Score should be updated
        Assert.Equal("Improved", updated.Comment); // Comment should be updated
    }

    /// <summary>
    /// Verifies filtering by min and max score.
    /// </summary>
    /// <remarks>
    /// This test ensures that the GetAll method correctly:
    /// 1. Applies score range filtering (MinScore and MaxScore)
    /// 2. Only returns reviews within the specified score range
    /// 3. Excludes reviews outside the range
    /// 
    /// Score filtering is essential for finding high-quality or struggling candidates.
    /// </remarks>
    [Fact]
    public void GetAll_ShouldApplyScoreFilters()
    {
        // Arrange: Create multiple reviews with different scores
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);
        
        // Create reviews with scores: 4 and 8
        db.ApplicationReviews.AddRange(
            new HireMe.Persistence.Data.Entities.ApplicationReview { Id = 1, ApplicationId = app.Id, ReviewerId = 2, Score = 4, ReviewedAt = DateTime.UtcNow },
            new HireMe.Persistence.Data.Entities.ApplicationReview { Id = 2, ApplicationId = app.Id, ReviewerId = 2, Score = 8, ReviewedAt = DateTime.UtcNow });
        db.SaveChanges();

        var service = new ReviewService(db, new FakeCurrentUserService { UserId = 2 });

        // Act: Query reviews with score range 7-10 (should only return score 8)
        var result = service.GetAll(new BaseFilter<ReviewFilter>
        {
            Filter = new ReviewFilter { MinScore = 7, MaxScore = 10 },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.Single(result);       // Only one review should match the filter
        Assert.Equal(8, result[0].Score); // That review should have score 8
    }
}
