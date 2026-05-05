using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Interviews;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="InterviewService"/> using the Arrange-Act-Assert pattern.
/// Tests verify interview scheduling, completion, filtering, and data validation.
/// </summary>
/// <remarks>
/// These tests validate critical interview workflow logic:
/// - Interview creation requires a valid application
/// - CandidateId is automatically populated from the application
/// - Interview completion marks the interview as done and enables review creation
/// - Filtering by completion state separates pending from completed interviews
/// - Edit/delete/complete operations return false for non-existent interviews
/// </remarks>
public class InterviewServiceTests
{
    /// <summary>
    /// Verifies that Add creates interview and copies CandidateId from application.
    /// </summary>
    /// <remarks>
    /// This test ensures proper data consistency - when scheduling an interview:
    /// 1. CandidateId is automatically populated from the linked ApplicationId
    /// 2. InterviewerId is set from the request parameter
    /// 3. The interview is persisted to the database
    /// 
    /// Automatic CandidateId population prevents data entry errors and ensures integrity.
    /// </remarks>
    [Fact]
    public void Add_ShouldCreateInterview_AndSetCandidateFromApplication()
    {
        // Arrange: Set up basic data (user, candidate, job position)
        using var db = TestDbFactory.CreateInMemoryContext();
        var (user, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);

        // Create an interviewer user
        var interviewer = new ApplicationUser
        {
            Id = 5,
            FullName = "Interviewer",
            UserName = "interviewer@test.local",
            NormalizedUserName = "INTERVIEWER@TEST.LOCAL",
            Email = "interviewer@test.local",
            NormalizedEmail = "INTERVIEWER@TEST.LOCAL",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(interviewer);
        db.SaveChanges();

        // Create an application for this candidate
        var application = TestDataSeeder.SeedApplication(db, 100, candidate.Id, jobPosition.Id, ApplicationStatus.Applied);
        var service = new InterviewService(db);

        // Act: Schedule an interview for this application
        var id = service.Add(new CreateInterviewRequest
        {
            ApplicationId = application.Id,
            InterviewerId = interviewer.Id,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Initial interview"
        });

        // Assert: CandidateId should be automatically set from the application
        var created = db.Interviews.Single(i => i.Id == id);
        Assert.Equal(candidate.Id, created.CandidateId);  // Auto-populated from application
        Assert.Equal(interviewer.Id, created.InterviewerId);
    }

    /// <summary>
    /// Verifies that Add throws for missing application.
    /// </summary>
    /// <remarks>
    /// This test validates data integrity - we cannot schedule an interview without a valid application.
    /// This prevents orphaned interviews and maintains referential integrity.
    /// </remarks>
    [Fact]
    public void Add_ShouldThrow_WhenApplicationMissing()
    {
        // Arrange: Create service with empty database (no applications)
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new InterviewService(db);

        // Act & Assert: Attempting to create interview with non-existent application should throw
        Assert.Throws<InvalidOperationException>(() =>
            service.Add(new CreateInterviewRequest
            {
                ApplicationId = 999,  // This application doesn't exist
                InterviewerId = 1,
                ScheduledAt = DateTime.UtcNow
            }));
    }

    /// <summary>
    /// Verifies complete operation sets completion data.
    /// </summary>
    /// <remarks>
    /// This test validates interview completion workflow:
    /// 1. Interview is marked as completed with CompletedAt timestamp
    /// 2. Interview notes can be updated during completion (e.g., assessment results)
    /// 3. Completion is a prerequisite for creating a review on this application
    /// 
    /// The completion state enables the next workflow step (review creation).
    /// </remarks>
    [Fact]
    public void Complete_ShouldSetCompletedAt_AndUpdateNotes()
    {
        // Arrange: Create a scheduled (but incomplete) interview
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var interviewer = db.Users.Single(u => u.Id == 2);
        var application = TestDataSeeder.SeedApplication(db, 100, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);

        var interview = new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = interviewer.Id,
            ScheduledAt = DateTime.UtcNow
            // Note: CompletedAt is null (not yet completed)
        };
        db.Interviews.Add(interview);
        db.SaveChanges();

        var service = new InterviewService(db);
        var completedAt = DateTime.UtcNow;

        // Act: Mark the interview as complete
        var result = service.Complete(interview.Id, new CompleteInterviewRequest
        {
            CompletedAt = completedAt,
            Notes = "Passed"  // Store interview results/notes
        });

        // Assert: Interview should be marked as completed
        Assert.True(result);  // Complete should return true on success
        var saved = db.Interviews.Single(i => i.Id == interview.Id);
        Assert.Equal("Passed", saved.Notes);  // Notes should be persisted
        Assert.NotNull(saved.CompletedAt);     // CompletedAt should be set
    }

    /// <summary>
    /// Verifies completed filter returns only completed interviews.
    /// </summary>
    /// <remarks>
    /// This test ensures filtering by completion state works correctly:
    /// 1. When filtering for completed interviews (IsCompleted = true), only completed interviews are returned
    /// 2. Pending interviews (CompletedAt is null) are excluded from the results
    /// 
    /// This is important for finding interviews that are ready for review creation.
    /// </remarks>
    [Fact]
    public void GetAll_ShouldFilterByCompletionState()
    {
        // Arrange: Create both completed and pending interviews
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var interviewer = db.Users.Single(u => u.Id == 2);
        var app = TestDataSeeder.SeedApplication(db, 100, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);

        // Create one completed and one pending interview
        db.Interviews.AddRange(
            new Interview
            {
                Id = 1,
                ApplicationId = app.Id,
                CandidateId = candidate.Id,
                InterviewerId = interviewer.Id,
                ScheduledAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow  // This one is completed
            },
            new Interview
            {
                Id = 2,
                ApplicationId = app.Id,
                CandidateId = candidate.Id,
                InterviewerId = interviewer.Id,
                ScheduledAt = DateTime.UtcNow,
                CompletedAt = null  // This one is still pending
            });
        db.SaveChanges();

        var service = new InterviewService(db);

        // Act: Query only completed interviews
        var result = service.GetAll(new BaseFilter<InterviewFilter>
        {
            Filter = new InterviewFilter { IsCompleted = true },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert: Should return only the completed interview
        Assert.Single(result);
        Assert.NotNull(result[0].CompletedAt);  // Result should be completed
    }

    /// <summary>
    /// Verifies edit, complete and delete return false for missing interview.
    /// </summary>
    [Fact]
    public void Operations_ShouldReturnFalse_WhenInterviewMissing()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new InterviewService(db);

        // Act
        var edited = service.Edit(999, new UpdateInterviewRequest { Notes = "x" });
        var completed = service.Complete(999, new CompleteInterviewRequest { CompletedAt = DateTime.UtcNow });
        var deleted = service.Delete(999);

        // Assert
        Assert.False(edited);
        Assert.False(completed);
        Assert.False(deleted);
    }

    /// <summary>
    /// Verifies free text search can match interview notes.
    /// </summary>
    [Fact]
    public void GetAll_ShouldSupportFreeTextSearch()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, jobPosition, _) = TestDataSeeder.SeedBasicGraph(db);
        var interviewer = db.Users.Single(u => u.Id == 2);
        var app = TestDataSeeder.SeedApplication(db, 100, candidate.Id, jobPosition.Id, ApplicationStatus.Interview);

        db.Interviews.Add(new HireMe.Persistence.Data.Entities.Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = interviewer.Id,
            ScheduledAt = DateTime.UtcNow,
            Notes = "Deep dive into architecture"
        });
        db.SaveChanges();

        var service = new InterviewService(db);

        // Act
        var result = service.GetAll(new BaseFilter<InterviewFilter>
        {
            FreeTextSearch = "architecture",
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.Single(result);
        Assert.Contains("architecture", result[0].Notes!, StringComparison.OrdinalIgnoreCase);
    }
}
