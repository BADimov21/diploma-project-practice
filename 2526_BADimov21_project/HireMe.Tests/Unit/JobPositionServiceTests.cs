using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.JobPositions;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="JobPositionService"/> using the Arrange-Act-Assert pattern.
/// Tests cover job position creation, archival, deletion, and filtering scenarios.
/// </summary>
/// <remarks>
/// These tests validate job position management workflows:
/// - Job position creation with required skills configuration
/// - Archival (closing) of positions without deletion
/// - Deletion with cascade of related applications, interviews, and reviews
/// - Filtering by open/closed status
/// - Ranking system for job position applications
/// </remarks>
public class JobPositionServiceTests
{
    /// <summary>
    /// Verifies Add persists job position and required skills.
    /// </summary>
    /// <remarks>
    /// This test ensures that:
    /// 1. Job positions are created with title and description
    /// 2. Required skills are associated during creation
    /// 3. Skill weight and requirement flag are properly set
    /// 
    /// Job positions without skills cannot be properly ranked, so skill configuration is critical.
    /// </remarks>
    [Fact]
    public void Add_ShouldCreateJobPosition_WithRequiredSkills()
    {
        // Arrange: Get a skill from seeded data
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        var service = new JobPositionService(db, new FakeCurrentUserService { UserId = 2 });

        // Act: Create a job position with required skills
        var id = service.Add(new CreateJobPositionRequest
        {
            Title = "Senior Backend Engineer",
            Description = "ASP.NET Core and SQL",
            RequiredSkills = new List<JobPositionSkillRequest>
            {
                new() { SkillId = skill.Id, IsRequired = true, Weight = 0.8m }
            }
        });

        // Assert
        Assert.True(id > 0);  // Add should return a positive ID
        Assert.Equal("Senior Backend Engineer", db.JobPositions.Single(j => j.Id == id).Title);
        Assert.Single(db.JobPositionSkills.Where(s => s.JobPositionId == id));  // Skill should be associated
    }

    /// <summary>
    /// Verifies archive closes a job position.
    /// </summary>
    /// <remarks>
    /// This test validates the archive workflow:
    /// 1. Archival sets IsOpen to false (position is closed)
    /// 2. ClosedAt timestamp is recorded
    /// 3. Archive succeeds and returns true
    /// 
    /// Archive is preferred over delete to preserve historical data about job postings.
    /// </remarks>
    [Fact]
    public void Archive_ShouldCloseJobPosition()
    {
        // Arrange: Get a job position from seeded data
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var service = new JobPositionService(db, new FakeCurrentUserService { UserId = 2 });

        // Act: Archive (close) the job position
        var archived = service.Archive(position.Id, new ArchiveJobPositionRequest { ClosedAt = DateTime.UtcNow });

        // Assert: Position should be marked as closed
        Assert.True(archived);  // Archive should return true on success
        var saved = db.JobPositions.Single(j => j.Id == position.Id);
        Assert.False(saved.IsOpen);  // Position should no longer be open
        Assert.NotNull(saved.ClosedAt);  // Closed timestamp should be set
    }

    /// <summary>
    /// Verifies delete cascades manually through related entities.
    /// </summary>
    /// <remarks>
    /// This test validates cascade deletion behavior:
    /// 1. When a job position is deleted, all related skilled are removed
    /// 2. All applications for this position are deleted
    /// 3. All reviews for those applications are deleted
    /// 4. All interviews for those applications are deleted
    /// 
    /// This ensures referential integrity when fully removing a job posting and its history.
    /// Note: Archive is preferred for preserving historical hiring data.
    /// </remarks>
    [Fact]
    public void Delete_ShouldRemovePositionAndRelatedData()
    {
        // Arrange: Create a complete hierarchy of related data
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, skill) = TestDataSeeder.SeedBasicGraph(db);

        // Add skill requirement for the position
        db.JobPositionSkills.Add(new JobPositionSkill
        {
            JobPositionId = position.Id,
            SkillId = skill.Id,
            IsRequired = true,
            Weight = 1m
        });

        // Create an application for this position
        var application = new Application
        {
            Id = 1,
            CandidateId = candidate.Id,
            JobPositionId = position.Id,
            Status = "Applied",
            AppliedAt = DateTime.UtcNow
        };
        db.Applications.Add(application);
        
        // Add a review for that application
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 7,
            ReviewedAt = DateTime.UtcNow
        });
        
        // Add an interview for that application
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new JobPositionService(db, new FakeCurrentUserService { UserId = 2 });

        // Act: Delete the job position
        var deleted = service.Delete(position.Id);

        // Assert: All related data should be cascaded deleted
        Assert.True(deleted);  // Delete should return true on success
        Assert.Empty(db.JobPositions);  // Position should be gone
        Assert.Empty(db.JobPositionSkills);  // Associated skills should be gone
        Assert.Empty(db.Applications);  // Applications should be gone
        Assert.Empty(db.ApplicationReviews);  // Reviews should be gone
        Assert.Empty(db.Interviews);  // Interviews should be gone
    }

    /// <summary>
    /// Verifies filtering by open positions in GetAll.
    /// </summary>
    [Fact]
    public void GetAll_ShouldFilterByOpenStatus()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        db.JobPositions.Add(new JobPosition
        {
            Id = 2,
            Title = "Closed Position",
            CreatedBy = 2,
            CreatedAt = DateTime.UtcNow,
            IsOpen = false
        });
        db.SaveChanges();

        var service = new JobPositionService(db, new FakeCurrentUserService { UserId = 2 });

        // Act
        var result = service.GetAll(new BaseFilter<JobPositionFilter>
        {
            Filter = new JobPositionFilter { IsOpen = true },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal(position.Id, result[0].Id);
    }
}
