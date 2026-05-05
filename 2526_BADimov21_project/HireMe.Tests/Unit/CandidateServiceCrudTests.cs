using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.CandidateEducation;
using HireMe.DomainModel.DTOs.RequestDTOs.Candidates;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Extended CRUD and filtering tests for <see cref="CandidateService"/>.
/// Tests cover candidate profile management, education history, CV storage, and complex filtering scenarios.
/// </summary>
/// <remarks>
/// These tests validate comprehensive candidate profile operations:
/// - Add/Edit/Delete candidate profiles with CV data
/// - Education history lifecycle management
/// - CV file retrieval and filtering
/// - Advanced filtering by email, skills, and experience
/// - Free text search across candidate data
/// </remarks>
public class CandidateServiceCrudTests
{
    /// <summary>
    /// Verifies add, edit and delete operations for candidate profile.
    /// </summary>
    /// <remarks>
    /// This test validates the full lifecycle of a candidate profile:
    /// 1. Create: New candidate profile with CV data is persisted
    /// 2. Edit: Candidate notes can be updated
    /// 3. Delete: Candidate profile can be removed from database
    /// 
    /// Tests interaction with the User entity (1:1 relationship).
    /// </remarks>
    [Fact]
    public void CandidateCrud_ShouldAddEditAndDeleteCandidate()
    {
        // Arrange: Create a user to associate with the candidate profile
        using var db = TestDbFactory.CreateInMemoryContext();
        var user = new ApplicationUser
        {
            Id = 100,
            FullName = "Candidate User",
            UserName = "candidate-user@test.local",
            NormalizedUserName = "CANDIDATE-USER@TEST.LOCAL",
            Email = "candidate-user@test.local",
            NormalizedEmail = "CANDIDATE-USER@TEST.LOCAL",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act: Create, update, and delete a candidate
        var id = service.Add(new CreateCandidateRequest
        {
            UserId = user.Id,
            CVData = new byte[] { 1, 2, 3 },  // CV content
            CVFileName = "cv.pdf",
            CVContentType = "application/pdf",
            Notes = "Initial"
        });

        var edited = service.Edit(id, new UpdateCandidateRequest
        {
            Notes = "Updated notes"
        });

        var deleted = service.Delete(id);

        // Assert: Operations should succeed and candidate should be removed
        Assert.True(id > 0);       // Add should return a positive ID
        Assert.True(edited);       // Edit should return true
        Assert.True(deleted);      // Delete should return true
        Assert.Empty(db.Candidates);  // Candidate should be deleted from database
    }

    /// <summary>
    /// Verifies education lifecycle methods in candidate service.
    /// </summary>
    /// <remarks>
    /// This test validates education history management:
    /// 1. Add education: Create education record with institution, degree, dates
    /// 2. Edit education: Update degree, description, and other fields
    /// 3. Delete education: Remove education history from database
    /// 
    /// Education records are linked to candidate profiles and help build complete candidate profiles.
    /// </remarks>
    [Fact]
    public void EducationCrud_ShouldAddEditAndDeleteEducation()
    {
        // Arrange: Set up candidate with basic data
        using var db = TestDbFactory.CreateInMemoryContext();
        var (user, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act: Add, edit, and delete education record
        var eduId = service.AddEducation(new CreateCandidateEducationRequest
        {
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = "Bachelor",
            FieldOfStudy = "Software Engineering",
            StartDate = DateTime.UtcNow.AddYears(-4),
            EndDate = DateTime.UtcNow.AddYears(-1),
            IsCurrentlyEnrolled = false,
            Description = "Completed"
        });

        // Update the degree to Master
        var eduEdited = service.EditEducation(new UpdateCandidateEducationRequest
        {
            Id = eduId,
            Degree = "Master",
            Description = "Updated"
        });

        // Remove the education record
        var eduDeleted = service.DeleteEducation(eduId);

        // Assert
        Assert.True(eduId > 0);  // Add should return a positive ID
        Assert.True(eduEdited);  // Edit should return true
        Assert.True(eduDeleted); // Delete should return true
        Assert.Empty(db.CandidateEducations);  // All education records should be removed
    }

    /// <summary>
    /// Verifies filtering and CV retrieval behavior.
    /// </summary>
    /// <remarks>
    /// This test validates important candidate retrieval features:
    /// 1. Free text search across candidate notes (when available)
    /// 2. CV data retrieval returns file name, content type, and binary data
    /// 3. GetAll with filters returns matching candidates
    /// 
    /// CV retrieval is essential for recruiters to review candidate qualifications.
    /// </remarks>
    [Fact]
    public void GetAllAndGetCvData_ShouldReturnExpectedData()
    {
        // Arrange: Set up candidate with CV data and notes
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        candidate.CVData = new byte[] { 9, 9, 9 };
        candidate.CVFileName = "candidate.pdf";
        candidate.CVContentType = "application/pdf";
        candidate.Notes = "Strong profile";
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act: Search for candidates by keywords in notes
        var filtered = service.GetAll(new BaseFilter<CandidateFilter>
        {
            FreeTextSearch = "Strong",  // Search in Notes field
            Page = 1,
            PageSize = 10
        }).ToList();

        // Get the candidate's CV file
        var cv = service.GetCVData(candidate.Id);

        // Assert
        Assert.Single(filtered);  // Should find the candidate
        Assert.NotNull(cv.Data);  // CV data should be available
        Assert.Equal("candidate.pdf", cv.FileName);  // File name should be returned
        Assert.Equal("application/pdf", cv.ContentType);  // Content type should be returned
    }

    /// <summary>
    /// Verifies candidate filters by email, skill and years of experience.
    /// </summary>
    /// <remarks>
    /// This test validates complex filtering scenarios:
    /// 1. Filter by email address (exact match)
    /// 2. Filter by specific skills (candidate must have at least one)
    /// 3. Filter by minimum years of experience (calculated from skill start dates)
    /// 4. Filter by profile creation date range
    /// 
    /// These filters are essential for recruiters to find candidates matching specific job requirements.
    /// </remarks>
    [Fact]
    public void GetAll_ShouldApplyComplexFilters()
    {
        // Arrange: Create candidate with skill and specific timeline
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);

        candidate.CreatedAt = DateTime.UtcNow.AddDays(-2);
        // Assign skill with 3 years of experience
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-3)
        });
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act: Apply multiple complex filters
        var result = service.GetAll(new BaseFilter<CandidateFilter>
        {
            Filter = new CandidateFilter
            {
                Email = "candidate@test.local",  // Match candidate email
                SkillIds = new List<int> { skill.Id },  // Must have this skill
                MinYearsOfExperience = 2,  // At least 2 years
                CreatedAfter = DateTime.UtcNow.AddDays(-10),  // Created in last 10 days
                CreatedBefore = DateTime.UtcNow  // Before now
            },
            Page = 1,
            PageSize = 10
        }).ToList();

        // Assert
        Assert.Single(result);  // Should find exactly one candidate
        Assert.Equal(candidate.Id, result[0].Id);  // Should be our candidate
    }

    /// <summary>
    /// Verifies DeleteSkill returns false when target skill mapping does not exist.
    /// </summary>
    /// <remarks>
    /// This test validates error handling for edge cases:
    /// 1. Attempting to remove a skill from a non-existent candidate
    /// 2. Attempting to remove a non-existent skill
    /// 
    /// Should return false instead of throwing to allow graceful handling of invalid requests.
    /// </remarks>
    [Fact]
    public void DeleteSkill_ShouldReturnFalse_WhenSkillIsMissing()
    {
        // Arrange: Create service with empty database
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act: Try to delete skill for non-existent candidate
        var deleted = service.DeleteSkill(777, 888);  // Both IDs don't exist

        // Assert: Should return false, not throw
        Assert.False(deleted);
    }

    /// <summary>
    /// Verifies AddSkill updates StartedSkillAt when candidate already has the skill.
    /// </summary>
    [Fact]
    public void AddSkill_ShouldUpdateExistingSkill_WhenMappingAlreadyExists()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        var startedAt = DateTime.UtcNow.AddYears(-1);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = null
        });
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act
        var result = service.AddSkill(candidate.Id, new AddCandidateSkillRequest
        {
            SkillId = skill.Id,
            StartedSkillAt = startedAt
        });

        // Assert
        Assert.True(result);
        Assert.Equal(startedAt.Date, db.CandidateSkills.Single(cs => cs.CandidateId == candidate.Id && cs.SkillId == skill.Id).StartedSkillAt!.Value.Date);
    }

    /// <summary>
    /// Verifies AddSkill returns success without duplication when skill already exists and no date is provided.
    /// </summary>
    [Fact]
    public void AddSkill_ShouldReturnTrue_WhenExistingSkillAndNoUpdateNeeded()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        var startedAt = DateTime.UtcNow.AddYears(-2);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = startedAt
        });
        db.SaveChanges();

        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act
        var result = service.AddSkill(candidate.Id, new AddCandidateSkillRequest
        {
            SkillId = skill.Id,
            StartedSkillAt = null
        });

        // Assert
        Assert.True(result);
        Assert.Single(db.CandidateSkills.Where(cs => cs.CandidateId == candidate.Id && cs.SkillId == skill.Id));
    }

    /// <summary>
    /// Verifies AddEducation throws when candidate does not exist.
    /// </summary>
    [Fact]
    public void AddEducation_ShouldThrow_WhenCandidateMissing()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var service = new CandidateService(db, NullLogger<CandidateService>.Instance);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => service.AddEducation(new CreateCandidateEducationRequest
        {
            CandidateId = 999,
            Institution = "University",
            Degree = "Bachelor",
            StartDate = DateTime.UtcNow.AddYears(-3)
        }));
    }
}
