using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="RankingService"/> using the Arrange-Act-Assert pattern.
/// Tests validate candidate ranking algorithm which orders candidates by job fit score.
/// </summary>
/// <remarks>
/// These tests verify the ranking algorithm logic:
/// - Candidates are ranked by composite score (skills + experience + reviews)
/// - Ranking score combines multiple factors:
///   - Years of experience in required skills
///   - Average review score
///   - Skill match with job requirements
/// - Results are sorted in descending order (highest score first)
/// - Fallback to candidate profile data when application-level data is missing
/// 
/// Ranking is critical for recruiters to efficiently identify best candidates.
/// </remarks>
public class RankingServiceTests
{
    /// <summary>
    /// Verifies ranking returns candidates sorted by score in descending order.
    /// </summary>
    /// <remarks>
    /// This test validates ranking algorithm by:
    /// 1. Creating two candidates with different experience levels and review scores
    /// 2. Candidate A: 5 years experience, score 9 (high-quality)
    /// 3. Candidate B: 0 years experience, score 2 (poor fit)
    /// 4. Verifying Candidate A ranks higher than B
    /// 5. Confirming ranking scores are in descending order
    /// </remarks>
    [Fact]
    public void RankCandidatesForPosition_ShouldOrderByRankingScoreDescending()
    {
        // Arrange: Set up two candidates with different qualifications
        using var db = TestDbFactory.CreateInMemoryContext();

        // Create recruiter
        var recruiter = new ApplicationUser
        {
            Id = 1,
            FullName = "Recruiter",
            UserName = "recruiter@test.local",
            NormalizedUserName = "RECRUITER@TEST.LOCAL",
            Email = "recruiter@test.local",
            NormalizedEmail = "RECRUITER@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var skill = new Skill { Id = 1, Name = "C#" };

        var position = new JobPosition
        {
            Id = 1,
            Title = "Backend",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow,
            IsOpen = true,
            CreatedByNavigation = recruiter
        };

        // Candidate A: Experienced (5 years C#)
        var userA = new ApplicationUser
        {
            Id = 2,
            FullName = "Candidate A",
            UserName = "a@test.local",
            NormalizedUserName = "A@TEST.LOCAL",
            Email = "a@test.local",
            NormalizedEmail = "A@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        // Candidate B: No relevant skill
        var userB = new ApplicationUser
        {
            Id = 3,
            FullName = "Candidate B",
            UserName = "b@test.local",
            NormalizedUserName = "B@TEST.LOCAL",
            Email = "b@test.local",
            NormalizedEmail = "B@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var candidateA = new Candidate { Id = 1, UserId = userA.Id, User = userA, CreatedAt = DateTime.UtcNow };
        var candidateB = new Candidate { Id = 2, UserId = userB.Id, User = userB, CreatedAt = DateTime.UtcNow };

        db.Users.AddRange(recruiter, userA, userB);
        db.Candidates.AddRange(candidateA, candidateB);
        db.Skills.Add(skill);
        db.JobPositions.Add(position);
        db.JobPositionSkills.Add(new JobPositionSkill { JobPositionId = position.Id, SkillId = skill.Id, Weight = 1.0m, IsRequired = true });
        
        // Candidate A has 5 years of C# experience
        db.CandidateSkills.Add(new CandidateSkill { CandidateId = candidateA.Id, SkillId = skill.Id, StartedSkillAt = DateTime.UtcNow.AddYears(-5) });
        db.SaveChanges();

        // Create applications for both candidates
        var appA = new Application
        {
            Id = 1,
            CandidateId = candidateA.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Interview.ToString(),
            AppliedAt = DateTime.UtcNow
        };

        var appB = new Application
        {
            Id = 2,
            CandidateId = candidateB.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Interview.ToString(),
            AppliedAt = DateTime.UtcNow
        };

        db.Applications.AddRange(appA, appB);
        
        // Candidate A has excellent review (score 9)
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = appA.Id,
            ReviewerId = recruiter.Id,
            Score = 9,  // High score for candidate A
            ReviewedAt = DateTime.UtcNow
        });
        
        // Candidate B has poor review (score 2)
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 2,
            ApplicationId = appB.Id,
            ReviewerId = recruiter.Id,
            Score = 2,  // Low score for candidate B
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new RankingService(db, NullLogger<RankingService>.Instance);

        // Act: Rank candidates for the position
        var ranked = service.RankCandidatesForPosition(position.Id).ToList();

        // Assert: Candidate A should rank higher than B
        Assert.Equal(2, ranked.Count);  // Both candidates should be included
        Assert.True(ranked[0].RankingScore >= ranked[1].RankingScore);  // First should have higher or equal score
        Assert.Equal(candidateA.Id, ranked[0].CandidateId);  // Candidate A should be first
    }

    [Fact]
    public void RankCandidatesForPosition_ShouldUseCandidateProfileEducation_WhenApplicationEducationIsMissing()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var recruiter = new ApplicationUser
        {
            Id = 10,
            FullName = "Recruiter",
            UserName = "recruiter2@test.local",
            NormalizedUserName = "RECRUITER2@TEST.LOCAL",
            Email = "recruiter2@test.local",
            NormalizedEmail = "RECRUITER2@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var user = new ApplicationUser
        {
            Id = 20,
            FullName = "Candidate Education",
            UserName = "candidate.education@test.local",
            NormalizedUserName = "CANDIDATE.EDUCATION@TEST.LOCAL",
            Email = "candidate.education@test.local",
            NormalizedEmail = "CANDIDATE.EDUCATION@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var candidate = new Candidate { Id = 11, UserId = user.Id, User = user, CreatedAt = DateTime.UtcNow };

        var position = new JobPosition
        {
            Id = 15,
            Title = "Backend",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow,
            IsOpen = true,
            CreatedByNavigation = recruiter
        };

        var app = new Application
        {
            Id = 30,
            CandidateId = candidate.Id,
            JobPositionId = position.Id,
            Status = ApplicationStatus.Applied.ToString(),
            EducationLevel = null,
            RelevantExperienceYears = 0,
            AppliedAt = DateTime.UtcNow
        };

        db.Users.AddRange(recruiter, user);
        db.Candidates.Add(candidate);
        db.JobPositions.Add(position);
        db.Applications.Add(app);
        db.CandidateEducations.Add(new CandidateEducation
        {
            Id = 40,
            CandidateId = candidate.Id,
            Institution = "TU",
            Degree = "Магистър",
            StartDate = DateTime.UtcNow.AddYears(-5),
            EndDate = DateTime.UtcNow.AddYears(-1),
            IsCurrentlyEnrolled = false,
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new RankingService(db, NullLogger<RankingService>.Instance);

        // Act
        var ranked = service.RankCandidatesForPosition(position.Id).ToList();

        // Assert
        Assert.Single(ranked);
        Assert.Equal("Магистър", ranked[0].EducationLevel);
        Assert.Equal(90, ranked[0].EducationScore);
    }
}
