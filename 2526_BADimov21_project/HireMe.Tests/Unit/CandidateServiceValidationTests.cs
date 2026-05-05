using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for candidate validation scenarios in <see cref="CandidateService"/>.
/// </summary>
public class CandidateServiceValidationTests
{
    /// <summary>
    /// Verifies AddSkill throws when target candidate does not exist.
    /// </summary>
    /// <remarks>
    /// This test validates data integrity for skill assignment:
    /// - Attempting to add skill to non-existent candidate should throw
    /// - Prevents orphaned CandidateSkill records
    /// - Errors should propagate to the user interface for proper error handling
    /// </remarks>
    [Fact]
    public void AddSkill_ShouldThrow_WhenCandidateDoesNotExist()
    {
        // Arrange: Set up skill but no candidate
        using var db = TestDbFactory.CreateInMemoryContext();
        db.Skills.Add(new Skill { Id = 1, Name = "C#" });
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act & Assert: Should throw when candidate doesn't exist
        Assert.Throws<InvalidOperationException>(() =>
            service.AddSkill(999, new AddCandidateSkillRequest { SkillId = 1 }));  // Candidate 999 doesn't exist
    }

    /// <summary>
    /// Verifies AddSkill throws when requested skill does not exist.
    /// </summary>
    /// <remarks>
    /// This test validates skill reference integrity:
    /// - Cannot assign non-existent skills to candidates
    /// - Prevents invalid foreign key references
    /// - Service validates skill exists before creating CandidateSkill mapping
    /// </remarks>
    [Fact]
    public void AddSkill_ShouldThrow_WhenSkillDoesNotExist()
    {
        // Arrange: Create candidate but not skill
        using var db = TestDbFactory.CreateInMemoryContext();

        var user = new ApplicationUser
        {
            Id = 1,
            FullName = "Candidate",
            UserName = "candidate@test.local",
            NormalizedUserName = "CANDIDATE@TEST.LOCAL",
            Email = "candidate@test.local",
            NormalizedEmail = "CANDIDATE@TEST.LOCAL",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        db.Users.Add(user);
        db.Candidates.Add(new Candidate { Id = 1, UserId = user.Id, User = user, CreatedAt = DateTime.UtcNow });
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act & Assert: Should throw when skill doesn't exist
        Assert.Throws<InvalidOperationException>(() =>
            service.AddSkill(1, new AddCandidateSkillRequest { SkillId = 999 }));  // Skill 999 doesn't exist
    }
}
