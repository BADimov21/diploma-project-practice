using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Additional branch-focused tests for AnalyticsService calculations.
/// </summary>
public class AnalyticsServiceDeepCoverageTests
{
    [Fact]
    public void GetTimeToHire_ShouldReturnZeroDays_WhenNoInterviewsOrReviews()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        db.Applications.Add(new Application
        {
            Id = 100,
            CandidateId = candidate.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Hired.ToString(),
            AppliedAt = DateTime.UtcNow.AddDays(-15)
        });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act
        var result = service.GetTimeToHire().Single();

        // Assert
        Assert.Equal(position.Id, result.JobPositionId);
        Assert.Equal(1, result.HiredCandidatesCount);
        Assert.Equal(0, result.AverageDaysToHire);
        Assert.Equal(0, result.MedianDaysToHire);
    }

    [Fact]
    public void GetTimeToHire_ShouldUseEarliestCompletionDate_AfterAppliedAt()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);

        var appliedAt = DateTime.UtcNow.AddDays(-20);
        var app = new Application
        {
            Id = 101,
            CandidateId = candidate.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Hired.ToString(),
            AppliedAt = appliedAt
        };

        db.Applications.Add(app);
        db.Interviews.Add(new Interview
        {
            Id = 501,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = appliedAt.AddDays(6),
            CompletedAt = appliedAt.AddDays(5)
        });
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 601,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 9,
            ReviewedAt = appliedAt.AddDays(8)
        });
        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act
        var result = service.GetTimeToHire().Single();

        // Assert
        Assert.Equal(5, result.MinDaysToHire);
        Assert.Equal(5, result.MaxDaysToHire);
        Assert.Equal(5, result.MedianDaysToHire);
        Assert.Equal(5, result.AverageDaysToHire);
    }

    [Fact]
    public void GetRecruiterPerformance_ShouldApplyFilters_AndCalculateRates()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var recruiter = new ApplicationUser
        {
            Id = 20,
            FullName = "Recruiter One",
            UserName = "recruiter1@test.local",
            Email = "recruiter1@test.local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-1)
        };

        var recruiterOther = new ApplicationUser
        {
            Id = 21,
            FullName = "Recruiter Two",
            UserName = "recruiter2@test.local",
            Email = "recruiter2@test.local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-1)
        };

        var candidateUser = new ApplicationUser
        {
            Id = 30,
            FullName = "Candidate User",
            UserName = "candidate@test.local",
            Email = "candidate@test.local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-1)
        };

        var candidate = new Candidate { Id = 30, UserId = candidateUser.Id, CreatedAt = DateTime.UtcNow.AddMonths(-1) };

        var openPosition = new JobPosition
        {
            Id = 200,
            Title = "Open Position",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            IsOpen = true
        };

        var closedPosition = new JobPosition
        {
            Id = 201,
            Title = "Closed Position",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-9),
            ClosedAt = DateTime.UtcNow.AddDays(-1),
            IsOpen = false
        };

        var otherPosition = new JobPosition
        {
            Id = 202,
            Title = "Other Recruiter Position",
            CreatedBy = recruiterOther.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            IsOpen = true
        };

        db.Users.AddRange(recruiter, recruiterOther, candidateUser);
        db.Candidates.Add(candidate);
        db.JobPositions.AddRange(openPosition, closedPosition, otherPosition);

        db.Applications.AddRange(
            new Application
            {
                Id = 301,
                CandidateId = candidate.Id,
                JobPositionId = openPosition.Id,
                Status = ApplicationStatus.Applied.ToString(),
                AppliedAt = DateTime.UtcNow.AddDays(-7)
            },
            new Application
            {
                Id = 302,
                CandidateId = candidate.Id,
                JobPositionId = closedPosition.Id,
                Status = ApplicationStatus.Hired.ToString(),
                AppliedAt = DateTime.UtcNow.AddDays(-7)
            },
            new Application
            {
                Id = 303,
                CandidateId = candidate.Id,
                JobPositionId = otherPosition.Id,
                Status = ApplicationStatus.Hired.ToString(),
                AppliedAt = DateTime.UtcNow.AddDays(-7)
            });

        db.SaveChanges();

        var service = new AnalyticsService(db, NullLogger<AnalyticsService>.Instance);

        // Act
        var result = service.GetRecruiterPerformance(new AnalyticsFilter
        {
            CreatedBy = recruiter.Id,
            StartDate = DateTime.UtcNow.AddDays(-20),
            EndDate = DateTime.UtcNow.AddDays(1)
        }).ToList();

        // Assert
        var recruiterRow = Assert.Single(result);
        Assert.Equal(recruiter.Id, recruiterRow.RecruiterId);
        Assert.Equal(2, recruiterRow.TotalJobPositions);
        Assert.Equal(1, recruiterRow.ClosedPositions);
        Assert.Equal(2, recruiterRow.TotalApplications);
        Assert.Equal(1, recruiterRow.HiredCandidates);
        Assert.Equal(50, recruiterRow.HireRate);
        Assert.Equal(50, recruiterRow.PositionFillRate);
    }
}
