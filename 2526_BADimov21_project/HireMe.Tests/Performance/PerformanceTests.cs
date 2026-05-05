using System.Diagnostics;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Performance;

/// <summary>
/// Performance tests for service-level behavior under larger datasets.
/// Validates that algorithm implementations scale effectively with realistic data volumes.
/// </summary>
/// <remarks>
/// These tests verify:
/// - Ranking algorithm completes within acceptable timeframes (< 10 seconds)
/// - Database queries are efficient with larger result sets
/// - No N+1 query problems or exponential complexity
/// - Services handle 1500+ candidate records
/// 
/// Performance tests use [Trait("Category", "Performance")] to allow filtering during CI/CD pipelines
/// (can be run separately from unit tests due to longer execution time).
/// </remarks>
public class PerformanceTests
{
    /// <summary>
    /// Verifies ranking algorithm processes large input within an acceptable duration.
    /// </summary>
    /// <remarks>
    /// This test verifies the RankingService can efficiently rank 1500 candidates
    /// in under 10 seconds (10,000 ms). The test:
    /// 1. Creates 1500 candidate profiles with associated skills
    /// 2. Creates a job position with skill requirements
    /// 3. Runs the ranking algorithm
    /// 4. Measures execution time using Stopwatch
    /// 5. Verifies completion time doesn't exceed 10 seconds
    /// 
    /// If ranking takes longer than 10 seconds, it may indicate:
    /// - Inefficient database queries
    /// - Missing indexes
    /// - N+1 query problems
    /// - Algorithm complexity issues
    /// </remarks>
    [Fact]
    [Trait("Category", "Performance")]
    public void RankingService_ShouldHandleLargeDatasetWithinReasonableTime()
    {
        // Arrange: Set up large test dataset (1500 candidates)
        using var db = TestDbFactory.CreateInMemoryContext();

        // Create recruiter user
        var recruiter = new ApplicationUser
        {
            Id = 1,
            FullName = "Perf Recruiter",
            UserName = "perf_hr@test.local",
            NormalizedUserName = "PERF_HR@TEST.LOCAL",
            Email = "perf_hr@test.local",
            NormalizedEmail = "PERF_HR@TEST.LOCAL",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(recruiter);

        // Create skill
        var skill = new Skill { Id = 1, Name = "C#" };
        db.Skills.Add(skill);

        // Create job position with skill requirement
        var jobPosition = new JobPosition
        {
            Id = 1,
            Title = "Performance Backend",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow,
            IsOpen = true,
            CreatedByNavigation = recruiter
        };

        db.JobPositions.Add(jobPosition);
        db.JobPositionSkills.Add(new JobPositionSkill
        {
            JobPositionId = jobPosition.Id,
            SkillId = skill.Id,
            Weight = 1.0m,
            IsRequired = true
        });

        // Create 1500 candidate profiles with varied data
        const int candidatesCount = 1500;

        for (var i = 1; i <= candidatesCount; i++)
        {
            var user = new ApplicationUser
            {
                Id = i + 1,
                FullName = $"Candidate {i}",
                UserName = $"candidate{i}@test.local",
                NormalizedUserName = $"CANDIDATE{i}@TEST.LOCAL",
                Email = $"candidate{i}@test.local",
                NormalizedEmail = $"CANDIDATE{i}@TEST.LOCAL",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var candidate = new Candidate
            {
                Id = i,
                UserId = user.Id,
                User = user,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            db.Candidates.Add(candidate);
            
            // Add candidate skill with varying experience years
            db.CandidateSkills.Add(new CandidateSkill
            {
                CandidateId = candidate.Id,
                SkillId = skill.Id,
                StartedSkillAt = DateTime.UtcNow.AddYears(-((i % 10) + 1))  // 1-10 years experience
            });
            
            // Add application for candidate with varied statuses
            db.Applications.Add(new Application
            {
                Id = i,
                CandidateId = candidate.Id,
                JobPositionId = jobPosition.Id,
                Status = (i % 7 == 0 ? ApplicationStatus.Hired : ApplicationStatus.Interview).ToString(),
                AppliedAt = DateTime.UtcNow.AddDays(-i % 30)  // Various application dates
            });
        }

        db.SaveChanges();

        var service = new RankingService(db, NullLogger<RankingService>.Instance);

        // Act: Measure ranking algorithm execution time
        var sw = Stopwatch.StartNew();
        var ranked = service.RankCandidatesForPosition(jobPosition.Id).ToList();
        sw.Stop();

        // Assert: All candidates should be ranked within acceptable time
        Assert.Equal(candidatesCount, ranked.Count);  // All candidates ranked
        Assert.True(sw.ElapsedMilliseconds < 10000,  // Should complete in < 10 seconds
            $"Ranking took too long: {sw.ElapsedMilliseconds}ms for {candidatesCount} records.");
    }
}
