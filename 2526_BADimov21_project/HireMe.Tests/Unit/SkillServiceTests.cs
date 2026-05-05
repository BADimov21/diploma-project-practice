using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Skills;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="SkillService"/> using the Arrange-Act-Assert pattern.
/// Tests validate skill management, deduplication, and filtering across candidate/job position mappings.
/// </summary>
/// <remarks>
/// These tests verify critical skill management functionality:
/// - GetOrCreate pattern prevents duplicate skills with case-insensitive matching
/// - Skill names are trimmed and normalized
/// - Invalid (whitespace) skill names are rejected
/// - Edit and delete operations work correctly
/// - Free-text and advanced filtering by candidate/job position
/// - Required skills are properly marked in job positions
/// 
/// GetOrCreate is essential to maintain data integrity and prevent skill duplicates.
/// </remarks>
public class SkillServiceTests
{
    /// <summary>
    /// Verifies that GetOrCreate returns existing skill id when skill already exists.
    /// </summary>
    /// <remarks>
    /// This test validates the deduplication logic:
    /// 1. When a skill with matching name exists (case-insensitive), return its ID
    /// 2. Do NOT create a new skill (prevents duplicates)
    /// 3. Skill count remains 1 instead of increasing
    /// 
    /// This is critical for maintaining skill uniqueness across the system.
    /// </remarks>
    [Fact]
    public void GetOrCreate_ShouldReturnExistingId_WhenSkillExists()
    {
        // Arrange: Create initial skill "C#"
        using var db = TestDbFactory.CreateInMemoryContext();
        db.Skills.Add(new Skill { Id = 10, Name = "C#" });
        db.SaveChanges();
        var service = new SkillService(db);

        // Act: Call GetOrCreate with lowercase variant "c#"
        var id = service.GetOrCreate("c#");

        // Assert: Should return existing ID (10), not create new skill
        Assert.Equal(10, id);  // Should match existing skill ID
        Assert.Single(db.Skills);  // No new skill should be created
    }

    /// <summary>
    /// Verifies that GetOrCreate creates a new skill when no matching skill exists.
    /// </summary>
    /// <remarks>
    /// This test validates the creation path of GetOrCreate:
    /// 1. When no existing skill matches, create a new one
    /// 2. Trim whitespace from skill name ("  ASP.NET Core  " becomes "ASP.NET Core")
    /// 3. Return the new skill's ID
    /// 4. Skill is persisted to database
    /// </remarks>
    [Fact]
    public void GetOrCreate_ShouldCreateSkill_WhenSkillDoesNotExist()
    {
        // Arrange: Create empty database
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new SkillService(db);

        // Act: Call GetOrCreate with new skill (with extra whitespace)
        var id = service.GetOrCreate("  ASP.NET Core  ");

        // Assert: New skill should be created with trimmed name
        Assert.True(id > 0);  // Should return positive ID
        Assert.Equal("ASP.NET Core", db.Skills.Single().Name);  // Name should be trimmed
    }

    /// <summary>
    /// Verifies that GetOrCreate rejects invalid skill names.
    /// </summary>
    /// <remarks>
    /// Input validation is critical:
    /// - Whitespace-only strings should be rejected
    /// - Should throw ArgumentException for invalid input
    /// - Prevents creation of empty or meaningless skill records
    /// </remarks>
    [Fact]
    public void GetOrCreate_ShouldThrow_WhenNameIsWhitespace()
    {
        // Arrange: Create empty database
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new SkillService(db);

        // Act & Assert: Whitespace-only string should throw
        Assert.Throws<ArgumentException>(() => service.GetOrCreate("   "));
    }

    /// <summary>
    /// Verifies edit and delete operations for skill records.
    /// </summary>
    /// <remarks>
    /// This test validates lifecycle operations:
    /// 1. Edit: Update skill name (JS → JavaScript)
    /// 2. Delete: Remove skill from database
    /// Both operations should return true and persist correctly.
    /// </remarks>
    [Fact]
    public void EditAndDelete_ShouldUpdateAndRemoveSkill()
    {
        // Arrange: Create initial skill
        using var db = TestDbFactory.CreateInMemoryContext();
        db.Skills.Add(new Skill { Id = 1, Name = "JS" });
        db.SaveChanges();
        var service = new SkillService(db);

        // Act: Edit name and then delete
        var edited = service.Edit(1, new UpdateSkillRequest { Name = "JavaScript" });
        var deleted = service.Delete(1);

        // Assert: Both operations should succeed
        Assert.True(edited);  // Edit should return true
        Assert.True(deleted);  // Delete should return true
        Assert.Empty(db.Skills);  // Skill should be removed from database
    }

    /// <summary>
    /// Verifies free-text filtering in GetAll.
    /// </summary>
    /// <remarks>
    /// This test validates skill search functionality:
    /// - Free text search matches partial skill names (case-insensitive)
    /// - "SQ" should match "SQL"
    /// - Only matching skills are returned
    /// </remarks>
    [Fact]
    public void GetAll_ShouldFilterBySearchText()
    {
        // Arrange: Create multiple skills
        using var db = TestDbFactory.CreateInMemoryContext();
        db.Skills.AddRange(
            new Skill { Id = 1, Name = "C#" },
            new Skill { Id = 2, Name = "SQL" },
            new Skill { Id = 3, Name = "Docker" });
        db.SaveChanges();

        var service = new SkillService(db);

        // Act: Search for "SQ" (partial match)
        var result = service.GetAll(new BaseFilter<SkillFilter>
        {
            FreeTextSearch = "SQ",  // Should match "SQL"
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert: Only "SQL" should match
        Assert.Single(result);
        Assert.Equal("SQL", result[0].Name);
    }

    /// <summary>
    /// Verifies advanced filters by candidate and job-position mappings.
    /// </summary>
    /// <remarks>
    /// This test validates complex filtering scenarios:
    /// 1. Filter by candidate (find skills for specific candidate)
    /// 2. Filter by job position (find required skills)
    /// 3. Filter by IsRequiredInAnyPosition (skills marked as required)
    /// 4. Filter by skill name
    /// 
    /// All filters must be applied together (AND logic).
    /// </remarks>
    [Fact]
    public void GetAll_ShouldApplyCandidateAndPositionFilters()
    {
        // Arrange: Create candidate with skill and job position requiring that skill
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, skill) = TestDataSeeder.SeedBasicGraph(db);

        // Map candidate to skill
        db.CandidateSkills.Add(new CandidateSkill { CandidateId = candidate.Id, SkillId = skill.Id, StartedSkillAt = DateTime.UtcNow.AddYears(-2) });
        // Require skill in job position
        db.JobPositionSkills.Add(new JobPositionSkill { JobPositionId = position.Id, SkillId = skill.Id, IsRequired = true, Weight = 1m });
        db.SaveChanges();

        var service = new SkillService(db);

        // Act: Apply all filters together
        var filtered = service.GetAll(new BaseFilter<SkillFilter>
        {
            Filter = new SkillFilter
            {
                CandidateId = candidate.Id,  // Candidate must have this skill
                JobPositionId = position.Id,  // Position must require it
                IsRequiredInAnyPosition = true,  // marked as required
                Name = "C#"  // name must match or contain this
            },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert: Should find the skill matching all criteria
        Assert.Single(filtered);
        Assert.Equal(skill.Id, filtered[0].Id);
    }
}
