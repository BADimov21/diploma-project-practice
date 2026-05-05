using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;

namespace HireMe.Tests.Common;

internal static class TestDataSeeder
{
    public static (ApplicationUser user, Candidate candidate, JobPosition jobPosition, Skill skill) SeedBasicGraph(HireMeDbContext db)
    {
        var user = new ApplicationUser
        {
            Id = 1,
            FullName = "Test Candidate",
            UserName = "candidate@test.local",
            NormalizedUserName = "CANDIDATE@TEST.LOCAL",
            Email = "candidate@test.local",
            NormalizedEmail = "CANDIDATE@TEST.LOCAL",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var recruiter = new ApplicationUser
        {
            Id = 2,
            FullName = "HR Recruiter",
            UserName = "hr@test.local",
            NormalizedUserName = "HR@TEST.LOCAL",
            Email = "hr@test.local",
            NormalizedEmail = "HR@TEST.LOCAL",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var candidate = new Candidate
        {
            Id = 1,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            User = user
        };

        var jobPosition = new JobPosition
        {
            Id = 1,
            Title = "Backend Developer",
            Description = "C# and SQL",
            CreatedBy = recruiter.Id,
            CreatedAt = DateTime.UtcNow,
            IsOpen = true,
            CreatedByNavigation = recruiter
        };

        var skill = new Skill
        {
            Id = 1,
            Name = "C#"
        };

        db.Users.AddRange(user, recruiter);
        db.Candidates.Add(candidate);
        db.JobPositions.Add(jobPosition);
        db.Skills.Add(skill);
        db.SaveChanges();

        return (user, candidate, jobPosition, skill);
    }

    public static Application SeedApplication(HireMeDbContext db, int id, int candidateId, int jobPositionId, ApplicationStatus status, string? source = null)
    {
        var application = new Application
        {
            Id = id,
            CandidateId = candidateId,
            JobPositionId = jobPositionId,
            Status = status.ToString(),
            Source = source,
            AppliedAt = DateTime.UtcNow
        };

        db.Applications.Add(application);
        db.SaveChanges();

        return application;
    }
}
