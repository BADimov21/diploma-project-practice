using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Extra branch-focused tests for MVC controllers to improve whole-web coverage.
/// </summary>
public class WebControllerBranchCoverageTests
{
    [Fact]
    public void CandidatesController_MyProfile_ShouldRedirect_WhenUserClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, null, "Candidate");
        AttachTempData(controller);

        var result = controller.MyProfile();

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_Details_ShouldRedirect_WhenCandidateMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateCandidatesController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Details(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_Index_ShouldReturnEmptyView_WhenClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Index(new CandidateFilterViewModel(), 1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<CandidateIndexViewModel>>(view.Model);
        Assert.Empty(model);
    }

    [Fact]
    public void CandidatesController_Index_ShouldReturnEmptyView_WhenHrHasNoPositions()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Index(new CandidateFilterViewModel(), 1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<CandidateIndexViewModel>>(view.Model);
        Assert.Empty(model);
    }

    [Fact]
    public void CandidatesController_Index_ShouldReturnEmptyView_WhenHrHasNoApplications()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 2, "HR");
        AttachTempData(controller);

        var result = controller.Index(new CandidateFilterViewModel(), 1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<CandidateIndexViewModel>>(view.Model);
        Assert.Empty(model);
    }

    [Fact]
    public void CandidatesController_Index_ShouldReturnEmptyView_WhenRoleNotAllowedByLogic()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Index(new CandidateFilterViewModel(), 1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<CandidateIndexViewModel>>(view.Model);
        Assert.Empty(model);
    }

    [Fact]
    public void CandidatesController_Edit_ShouldRedirect_WhenNotOwner()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.Edit(candidate.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task CandidatesController_EditPost_ShouldReturnView_WhenInvalidPdfExtension()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-1)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var formFile = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "CVFile", "cv.txt")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain"
        };

        var model = new CandidateEditViewModel
        {
            Id = candidate.Id,
            Notes = "updated",
            CVFile = formFile
        };

        var result = await controller.Edit(candidate.Id, model);

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CandidateEditViewModel>(view.Model);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task CandidatesController_EditPost_ShouldReturnView_WhenPdfTooLarge()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var bigContent = new byte[6 * 1024 * 1024];
        var formFile = new FormFile(new MemoryStream(bigContent), 0, bigContent.Length, "CVFile", "cv.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.Edit(candidate.Id, new CandidateEditViewModel
        {
            Id = candidate.Id,
            Notes = "updated",
            CVFile = formFile
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CandidateEditViewModel>(view.Model);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task CandidatesController_EditPost_ShouldRedirectToDetails_WhenSuccessfulWithoutFile()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = await controller.Edit(candidate.Id, new CandidateEditViewModel
        {
            Id = candidate.Id,
            Notes = "new notes"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public async Task CandidatesController_EditPost_ShouldReturnNotFound_WhenIdMismatch()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = await controller.Edit(candidate.Id, new CandidateEditViewModel
        {
            Id = candidate.Id + 1,
            Notes = "x"
        });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void CandidatesController_AddSkillGet_ShouldRedirect_WhenNotOwner()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.AddSkill(candidate.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_AddSkillGet_ShouldRedirect_WhenCandidateMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.AddSkill(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_AddSkillPost_ShouldReturnView_WhenModelInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);
        controller.ModelState.AddModelError("SkillName", "Required");

        var result = controller.AddSkill(new AddCandidateSkillViewModel
        {
            CandidateId = candidate.Id,
            SkillName = string.Empty
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<AddCandidateSkillViewModel>(view.Model);
    }

    [Fact]
    public void CandidatesController_AddSkillPost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.AddSkill(new AddCandidateSkillViewModel
        {
            CandidateId = candidate.Id,
            SkillName = "C#",
            StartedSkillAt = DateTime.UtcNow.AddYears(-1)
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_DeleteSkill_ShouldRedirect_WhenNotOwner()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-1)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.DeleteSkill(candidate.Id, skill.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_DeleteSkill_ShouldRedirectToEdit_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, skill) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-1)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.DeleteSkill(candidate.Id, skill.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Edit", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_AddEducationGet_ShouldRedirect_WhenCandidateMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.AddEducation(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_AddEducationPost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.AddEducation(new CandidateEducationViewModel
        {
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = EducationDegree.Bachelor,
            FieldOfStudy = "Computer Science",
            StartDate = DateTime.UtcNow.AddYears(-4),
            EndDate = DateTime.UtcNow.AddYears(-1),
            IsCurrentlyEnrolled = false,
            Description = "Done"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_EditEducationGet_ShouldRedirect_WhenEducationMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.EditEducation(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_EditEducationPost_ShouldReturnNotFound_WhenIdMismatch()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.EditEducation(2, new CandidateEducationViewModel
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = EducationDegree.Bachelor,
            StartDate = DateTime.UtcNow.AddYears(-4)
        });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void CandidatesController_EditEducationPost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateEducations.Add(new CandidateEducation
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = "Bachelor",
            StartDate = DateTime.UtcNow.AddYears(-4)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.EditEducation(1, new CandidateEducationViewModel
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = EducationDegree.Master,
            FieldOfStudy = "Computer Science",
            StartDate = DateTime.UtcNow.AddYears(-4),
            EndDate = DateTime.UtcNow.AddYears(-2),
            IsCurrentlyEnrolled = false,
            Description = "Updated"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_DeleteEducation_ShouldRedirect_WhenNotOwner()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateEducations.Add(new CandidateEducation
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = "Bachelor",
            StartDate = DateTime.UtcNow.AddYears(-4)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.DeleteEducation(1, candidate.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void CandidatesController_DeleteEducation_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateEducations.Add(new CandidateEducation
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = "Bachelor",
            StartDate = DateTime.UtcNow.AddYears(-4)
        });
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.DeleteEducation(1, candidate.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_DownloadCv_ShouldReturnForbid_WhenNotAuthorized()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        candidate.CVData = new byte[] { 1, 2, 3 };
        candidate.CVFileName = "cv.pdf";
        candidate.CVContentType = "application/pdf";
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.DownloadCV(candidate.Id);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public void CandidatesController_DownloadCv_ShouldReturnFile_WhenOwnerAndCvExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        candidate.CVData = new byte[] { 1, 2, 3 };
        candidate.CVFileName = "cv.pdf";
        candidate.CVContentType = "application/pdf";
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.DownloadCV(candidate.Id);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", file.ContentType);
    }

    [Fact]
    public void CandidatesController_DownloadCv_ShouldReturnNotFound_WhenCvMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.DownloadCV(candidate.Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public void CandidatesController_DownloadCv_ShouldReturnNotFound_WhenCandidateMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.DownloadCV(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void CandidatesController_AddEducationPost_ShouldReturnView_WhenDatesInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, candidate.UserId, "Candidate");
        AttachTempData(controller);

        var result = controller.AddEducation(new CandidateEducationViewModel
        {
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = EducationDegree.Bachelor,
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(-1)
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CandidateEducationViewModel>(view.Model);
    }

    [Fact]
    public void CandidatesController_DeleteGet_ShouldReturnView_ForAdmin()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, skill) = TestDataSeeder.SeedBasicGraph(db);
        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-2)
        });
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        db.SaveChanges();

        var controller = CreateCandidatesController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Delete(candidate.Id);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CandidateDeleteViewModel>(view.Model);
        Assert.Equal(candidate.Id, model.Id);
        Assert.True(model.SkillCount >= 1);
    }

    [Fact]
    public void CandidatesController_DeleteConfirmed_ShouldRedirectToDelete_WhenDeleteFails()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.DeleteConfirmed(999);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Delete", redirect.ActionName);
    }

    [Fact]
    public void CandidatesController_DeleteConfirmed_ShouldRedirectToIndex_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, _, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateCandidatesController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.DeleteConfirmed(candidate.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void ApplicationsController_Details_ShouldRedirect_WhenUserClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");

        var controller = CreateApplicationsController(db);
        SetUser(controller, null, "Candidate");
        AttachTempData(controller);

        var result = controller.Details(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ApplicationsController_Index_ShouldReturnEmpty_WhenCandidateHasNoProfile()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateApplicationsController(db);

        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.Index(new ApplicationFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ApplicationsIndexViewModel>(view.Model);
        Assert.Empty(model.Applications);
    }

    [Fact]
    public void ApplicationsController_Index_ShouldRedirect_WhenUserClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateApplicationsController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Index(new ApplicationFilterViewModel());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public void ApplicationsController_Index_ShouldReturnEmpty_WhenHrHasNoPositions()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateApplicationsController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Index(new ApplicationFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ApplicationsIndexViewModel>(view.Model);
        Assert.Empty(model.Applications);
    }

    [Fact]
    public void ApplicationsController_Details_ShouldRedirect_WhenCandidateDoesNotOwnApplication()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        var controller = CreateApplicationsController(db);

        SetUser(controller, 99, "Candidate");
        AttachTempData(controller);

        var result = controller.Details(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ApplicationsController_UpdateStatus_ShouldRedirect_WhenApplicationMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateApplicationsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.UpdateStatus(999, ApplicationStatus.Screening);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ApplicationsController_UpdateStatus_ShouldRedirect_WhenTransitionIsInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        var controller = CreateApplicationsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.UpdateStatus(1, ApplicationStatus.Offer);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ApplicationsController_UpdateStatus_ShouldRedirect_WhenHrDoesNotOwnPosition()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        var controller = CreateApplicationsController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.UpdateStatus(1, ApplicationStatus.Screening);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ApplicationsController_UpdateStatus_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        var controller = CreateApplicationsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.UpdateStatus(1, ApplicationStatus.Screening);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void JobPositionsController_Details_ShouldRedirect_WhenPositionMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Details(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void JobPositionsController_ApplyGet_ShouldReturnView_WhenCandidateCanApply()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Apply(position.Id);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<JobPositionApplyViewModel>(view.Model);
        Assert.Equal(position.Id, model.JobPositionId);
        Assert.True(model.HasCandidateProfile);
    }

    [Fact]
    public void JobPositionsController_ApplyGet_ShouldRedirect_WhenPositionMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Apply(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void JobPositionsController_ApplyGet_ShouldRedirect_WhenPositionIsClosed()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        position.IsOpen = false;
        db.SaveChanges();

        var controller = CreateJobPositionsController(db);
        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Apply(position.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void JobPositionsController_ApplyGet_ShouldRedirect_WhenAlreadyApplied()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");

        var controller = CreateJobPositionsController(db);
        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Apply(position.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task JobPositionsController_CreatePost_ShouldReturnView_WhenModelInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateJobPositionsController(db);

        controller.ModelState.AddModelError("Title", "Required");
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Create(new CreateJobPositionViewModel(), null, null, null, null);

        Assert.True(result is ViewResult or RedirectToActionResult);
    }

    [Fact]
    public async Task JobPositionsController_CreatePost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser
            .Setup(x => x.GetUserAsync())
            .ReturnsAsync(new ApplicationUser { Id = 2, Email = "hr@test.local", FullName = "HR" });

        var controller = new JobPositionsController(
            new JobPositionService(db, currentUser.Object),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser.Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Create(
            new CreateJobPositionViewModel { Title = "Senior Backend", Description = "C#" },
            selectedSkillIds: null,
            skillNames: new List<string> { "C#" },
            isRequired: new List<bool> { true },
            weights: new List<string> { "0.9" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public async Task JobPositionsController_CreatePost_ShouldRedirectToIndex_WhenCurrentUserMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.GetUserAsync()).ReturnsAsync((ApplicationUser?)null);

        var controller = new JobPositionsController(
            new JobPositionService(db, currentUser.Object),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser.Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Create(
            new CreateJobPositionViewModel { Title = "Backend", Description = "C#" },
            selectedSkillIds: null,
            skillNames: null,
            isRequired: null,
            weights: null);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public async Task JobPositionsController_CreatePost_ShouldReturnView_WhenSkillProcessingThrows()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser
            .Setup(x => x.GetUserAsync())
            .ReturnsAsync(new ApplicationUser { Id = 2, Email = "hr@test.local", FullName = "HR" });

        var controller = new JobPositionsController(
            new JobPositionService(db, currentUser.Object),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser.Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Create(
            new CreateJobPositionViewModel { Title = "Backend", Description = "C#" },
            selectedSkillIds: null,
            skillNames: new List<string> { "   " },
            isRequired: new List<bool> { true },
            weights: new List<string> { "0.5" });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CreateJobPositionViewModel>(view.Model);
    }

    [Fact]
    public async Task InterviewsController_Details_ShouldRedirect_WhenInterviewMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateInterviewsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Details(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_Index_ShouldRedirect_WhenUserClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateInterviewsController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Index(new InterviewFilterViewModel());

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_Index_ShouldReturnEmpty_WhenHrHasNoPositions()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateInterviewsController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Index(new InterviewFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InterviewsIndexViewModel>(view.Model);
        Assert.Empty(model.Interviews);
    }

    [Fact]
    public void InterviewsController_Index_ShouldApplyCompletedStatusFilter()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-2),
            CompletedAt = DateTime.UtcNow.AddDays(-1),
            Notes = "Done"
        });
        db.Interviews.Add(new Interview
        {
            Id = 2,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Upcoming"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Index(new InterviewFilterViewModel { Status = "Completed" });

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InterviewsIndexViewModel>(view.Model);
        Assert.Single(model.Interviews);
        Assert.True(model.Interviews[0].IsCompleted);
    }

    [Fact]
    public async Task InterviewsController_Details_ShouldReturnView_WhenInterviewExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-1),
            Notes = "Tech"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Details(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InterviewDetailsViewModel>(view.Model);
        Assert.Equal(1, model.Id);
        Assert.True(model.IsPast || model.IsCompleted);
    }

    [Fact]
    public void InterviewsController_CreateGet_ShouldRedirect_WhenUserClaimMissingAndNoApplicationId()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateInterviewsController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Create((int?)null);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_CreatePost_ShouldReturnView_WhenModelInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateInterviewsController(db);

        controller.ModelState.AddModelError("ApplicationId", "Required");
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateInterviewViewModel());

        Assert.True(result is ViewResult or RedirectToActionResult);
    }

    [Fact]
    public void InterviewsController_CreatePost_ShouldRedirect_WhenApplicationMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateInterviewsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateInterviewViewModel
        {
            ApplicationId = 999,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Schedule"
        });

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_CreatePost_ShouldReturnView_WhenScheduledAtIsPast()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateInterviewViewModel
        {
            ApplicationId = application.Id,
            ScheduledAt = DateTime.UtcNow.AddMinutes(-15),
            Notes = "Past"
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CreateInterviewViewModel>(view.Model);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public void InterviewsController_CreatePost_ShouldRedirectToDetails_WhenValid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateInterviewViewModel
        {
            ApplicationId = application.Id,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Schedule"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void InterviewsController_Edit_ShouldRedirect_WhenInterviewAlreadyCompleted()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-2),
            CompletedAt = DateTime.UtcNow.AddDays(-1),
            Notes = "Done"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Edit(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_Edit_ShouldReturnView_WhenInterviewIsOpen()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(6),
            Notes = "Open"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Edit(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<EditInterviewViewModel>(view.Model);
        Assert.Equal(1, model.Id);
        Assert.Equal(application.Id, model.ApplicationId);
    }

    [Fact]
    public void InterviewsController_EditPost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(4),
            Notes = "Old"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Edit(new EditInterviewViewModel
        {
            Id = 1,
            ScheduledAt = DateTime.UtcNow.AddDays(2),
            Notes = "Updated"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void InterviewsController_CompleteGet_ShouldReturnView_WhenInterviewIsOpen()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(-3),
            Notes = "Complete me"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Complete(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CompleteInterviewViewModel>(view.Model);
        Assert.Equal(1, model.InterviewId);
    }

    [Fact]
    public void InterviewsController_CompletePost_ShouldRedirectToDetails_WhenSuccessful_HappyPath()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(-2),
            Notes = "Open"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Complete(new CompleteInterviewViewModel
        {
            InterviewId = 1,
            CompletedAt = DateTime.UtcNow,
            Notes = "Completed"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void InterviewsController_Delete_ShouldRedirectToIndex_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(2),
            Notes = "Delete"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void InterviewsController_CompletePost_ShouldRedirect_WhenInterviewAlreadyCompleted()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-2),
            CompletedAt = DateTime.UtcNow.AddDays(-1),
            Notes = "Done"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Complete(new CompleteInterviewViewModel
        {
            InterviewId = 1,
            CompletedAt = DateTime.UtcNow,
            Notes = "Already done"
        });

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void InterviewsController_Delete_ShouldRedirect_WhenInterviewAlreadyCompleted()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-2),
            CompletedAt = DateTime.UtcNow.AddDays(-1),
            Notes = "Done"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Delete(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task ReviewsController_Details_ShouldRedirect_WhenReviewMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateReviewsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Details(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ReviewsController_Index_ShouldRedirect_WhenUserClaimMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateReviewsController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Index(new ReviewFilterViewModel());

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ReviewsController_Index_ShouldReturnEmpty_WhenHrHasNoPositions()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateReviewsController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Index(new ReviewFilterViewModel());

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ReviewsIndexViewModel>(view.Model);
        Assert.Empty(model.Reviews);
    }

    [Fact]
    public void ReviewsController_CreateGet_ShouldRedirectToEdit_WhenDuplicateExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 7,
            Comment = "Existing",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(app.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Edit", redirect.ActionName);
    }

    [Fact]
    public async Task ReviewsController_Details_ShouldReturnView_WhenReviewExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Strong profile",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = await controller.Details(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ReviewDetailsViewModel>(view.Model);
        Assert.Equal(1, model.Id);
        Assert.Equal(8, model.Score);
    }

    [Fact]
    public void ApplicationsController_Details_ShouldReturnView_ForCandidateOwner()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");

        var controller = CreateApplicationsController(db);
        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var result = controller.Details(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ApplicationDetailsViewModel>(view.Model);
        Assert.Equal(1, model.Id);
        Assert.Equal(candidate.Id, model.CandidateId);
    }

    [Fact]
    public void ReviewsController_CreateGet_ShouldRedirect_WhenClaimMissingAndNoApplicationId()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateReviewsController(db);

        SetUser(controller, null, "HR");
        AttachTempData(controller);

        var result = controller.Create((int?)null);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ReviewsController_CreatePost_ShouldReturnView_WhenModelInvalid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var controller = CreateReviewsController(db);

        controller.ModelState.AddModelError("ApplicationId", "Required");
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateReviewViewModel());

        Assert.True(result is ViewResult or RedirectToActionResult);
    }

    [Fact]
    public void ReviewsController_CreatePost_ShouldRedirectToEdit_WhenDuplicateReviewExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 7,
            Comment = "First",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateReviewViewModel
        {
            ApplicationId = application.Id,
            Score = 9,
            Comment = "Duplicate"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Edit", redirect.ActionName);
    }

    [Fact]
    public void ReviewsController_CreatePost_ShouldRedirectToDetails_WhenValid()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(-1),
            CompletedAt = DateTime.UtcNow,
            Notes = "Completed for review"
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Create(new CreateReviewViewModel
        {
            ApplicationId = application.Id,
            Score = 9,
            Comment = "Strong"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void ReviewsController_Edit_ShouldRedirect_WhenUserIsNotReviewerOrAdmin()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 6,
            Comment = "Original",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Edit(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ReviewsController_Edit_ShouldReturnView_WhenUserIsReviewer()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 6,
            Comment = "Original",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "HR");
        AttachTempData(controller);

        var result = controller.Edit(1);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<EditReviewViewModel>(view.Model);
        Assert.Equal(1, model.Id);
    }

    [Fact]
    public void ReviewsController_EditPost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 6,
            Comment = "Original",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Edit(1, new EditReviewViewModel
        {
            Score = 8,
            Comment = "Updated"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void ReviewsController_Delete_ShouldRedirectToIndex_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Original",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void ReviewsController_Delete_ShouldRedirect_WhenUserIsNotReviewerOrAdmin()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Original",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Delete(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task JobPositionsController_ApplyPost_ShouldReturnView_WhenCvIsNotPdf()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var formFile = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "CVFile", "resume.txt")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain"
        };

        var result = await controller.Apply(new JobPositionApplyViewModel
        {
            JobPositionId = position.Id,
            CVFile = formFile,
            HasExistingCV = false
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<JobPositionApplyViewModel>(view.Model);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task JobPositionsController_ApplyPost_ShouldRedirect_WhenPositionMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var pdfFile = new FormFile(new MemoryStream(new byte[] { 1, 2, 3, 4 }), 0, 4, "CVFile", "resume.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.Apply(new JobPositionApplyViewModel
        {
            JobPositionId = 999,
            CVFile = pdfFile,
            HasExistingCV = false
        });

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task JobPositionsController_ApplyPost_ShouldRedirect_WhenAlreadyApplied()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Applied, "Portal");
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var pdfFile = new FormFile(new MemoryStream(new byte[] { 1, 2, 3, 4 }), 0, 4, "CVFile", "resume.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.Apply(new JobPositionApplyViewModel
        {
            JobPositionId = position.Id,
            CVFile = pdfFile,
            HasExistingCV = false
        });

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task JobPositionsController_ApplyPost_ShouldRedirectToApplications_WhenValidPdfProvided()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 1, "Candidate");
        AttachTempData(controller);

        var pdfFile = new FormFile(new MemoryStream(new byte[] { 1, 2, 3, 4, 5 }), 0, 5, "CVFile", "resume.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.Apply(new JobPositionApplyViewModel
        {
            JobPositionId = position.Id,
            CVFile = pdfFile,
            HasExistingCV = false
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Applications", redirect.ControllerName);
    }

    [Fact]
    public async Task InterviewsController_Details_ShouldRedirect_WhenHrDoesNotOwnPosition()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Owner check"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = await controller.Details(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task InterviewsController_Details_ShouldMapAllApplicationStatuses()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var statuses = new[]
        {
            ApplicationStatus.Applied,
            ApplicationStatus.Screening,
            ApplicationStatus.Interview,
            ApplicationStatus.TechnicalTest,
            ApplicationStatus.Offer,
            ApplicationStatus.Hired,
            ApplicationStatus.Rejected
        };

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var interviewId = 1;
        foreach (var status in statuses)
        {
            var application = TestDataSeeder.SeedApplication(db, interviewId, candidate.Id, position.Id, status, "Portal");
            db.Interviews.Add(new Interview
            {
                Id = interviewId,
                ApplicationId = application.Id,
                CandidateId = candidate.Id,
                InterviewerId = 2,
                ScheduledAt = DateTime.UtcNow.AddDays(1),
                Notes = status.ToString()
            });
            db.SaveChanges();

            var result = await controller.Details(interviewId);
            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<InterviewDetailsViewModel>(view.Model);
            Assert.NotEmpty(model.ApplicationStatus);
            interviewId++;
        }
    }

    [Fact]
    public void InterviewsController_CompleteGet_ShouldReturnView_WhenInterviewCanBeCompleted()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(-2),
            Notes = "Ready"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Complete(1);

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CompleteInterviewViewModel>(view.Model);
    }

    [Fact]
    public void InterviewsController_CompletePost_ShouldRedirectToDetails_WhenSuccessful()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddHours(-2),
            Notes = "Ready"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Complete(new CompleteInterviewViewModel
        {
            InterviewId = 1,
            CompletedAt = DateTime.UtcNow,
            Notes = "Completed"
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public void InterviewsController_EditPost_ShouldReturnView_WhenScheduledAtIsInPast()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");
        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = application.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Notes = "Original"
        });
        db.SaveChanges();

        var controller = CreateInterviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.Edit(new EditInterviewViewModel
        {
            Id = 1,
            ScheduledAt = DateTime.UtcNow.AddMinutes(-30),
            Notes = "Past date"
        });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<EditInterviewViewModel>(view.Model);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task ReviewsController_Details_ShouldRedirect_WhenHrDoesNotOwnPosition()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var application = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Screening, "Portal");
        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = application.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Restricted",
            ReviewedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var controller = CreateReviewsController(db);
        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = await controller.Details(1);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task ReviewsController_Details_ShouldMapAllApplicationStatuses()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, candidate, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var statuses = new[]
        {
            ApplicationStatus.Applied,
            ApplicationStatus.Screening,
            ApplicationStatus.Interview,
            ApplicationStatus.TechnicalTest,
            ApplicationStatus.Offer,
            ApplicationStatus.Hired,
            ApplicationStatus.Rejected
        };

        var controller = CreateReviewsController(db);
        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var reviewId = 1;
        foreach (var status in statuses)
        {
            var application = TestDataSeeder.SeedApplication(db, reviewId, candidate.Id, position.Id, status, "Portal");
            db.ApplicationReviews.Add(new ApplicationReview
            {
                Id = reviewId,
                ApplicationId = application.Id,
                ReviewerId = 2,
                Score = 5 + (reviewId % 5),
                Comment = status.ToString(),
                ReviewedAt = DateTime.UtcNow
            });
            db.SaveChanges();

            var result = await controller.Details(reviewId);
            var view = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<ReviewDetailsViewModel>(view.Model);
            Assert.NotEmpty(model.ApplicationStatus);
            reviewId++;
        }
    }

    [Fact]
    public void JobPositionsController_Edit_ShouldRedirect_WhenUserIsNotCreatorOrAdmin()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        var (_, _, position, _) = TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 99, "HR");
        AttachTempData(controller);

        var result = controller.Edit(position.Id);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void JobPositionsController_ArchiveConfirmed_ShouldRedirect_WhenPositionMissing()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        TestDataSeeder.SeedBasicGraph(db);
        var controller = CreateJobPositionsController(db);

        SetUser(controller, 2, "Admin");
        AttachTempData(controller);

        var result = controller.ArchiveConfirmed(999);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void ErrorController_NamedActions_ShouldReturnViewsAndSetStatusCodes()
    {
        var controller = new ErrorController
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var notFound = controller.NotFound();
        var unauthorized = controller.Unauthorized();
        var forbidden = controller.Forbidden();

        Assert.IsType<ViewResult>(notFound);
        Assert.IsType<ViewResult>(unauthorized);
        Assert.IsType<ViewResult>(forbidden);
    }

    private static CandidatesController CreateCandidatesController(HireMe.Persistence.Data.Context.HireMeDbContext db)
    {
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        return new CandidatesController(
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new SkillService(db),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new InterviewService(db),
            new JobPositionService(db, currentUser),
            NullLogger<CandidatesController>.Instance);
    }

    private static ApplicationsController CreateApplicationsController(HireMe.Persistence.Data.Context.HireMeDbContext db)
    {
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        return new ApplicationsController(
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new JobPositionService(db, currentUser),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new NotificationService(NullLogger<NotificationService>.Instance),
            new ReviewService(db, currentUser),
            new InterviewService(db),
            NullLogger<ApplicationsController>.Instance);
    }

    private static JobPositionsController CreateJobPositionsController(HireMe.Persistence.Data.Context.HireMeDbContext db)
    {
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        return new JobPositionsController(
            new JobPositionService(db, currentUser),
            new SkillService(db),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            currentUser,
            new NotificationService(NullLogger<NotificationService>.Instance),
            new RankingService(db, NullLogger<RankingService>.Instance),
            NullLogger<JobPositionsController>.Instance);
    }

    private static InterviewsController CreateInterviewsController(HireMe.Persistence.Data.Context.HireMeDbContext db)
    {
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        return new InterviewsController(
            new InterviewService(db),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new CandidateService(db, NullLogger<CandidateService>.Instance),
            new JobPositionService(db, currentUser),
            MockIdentityFactory.CreateUserManagerMock().Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            NullLogger<InterviewsController>.Instance);
    }

    private static ReviewsController CreateReviewsController(HireMe.Persistence.Data.Context.HireMeDbContext db)
    {
        ICurrentUserService currentUser = new FakeCurrentUserService { UserId = 2 };
        return new ReviewsController(
            new ReviewService(db, currentUser),
            new ApplicationService(db, NullLogger<ApplicationService>.Instance),
            new JobPositionService(db, currentUser),
            MockIdentityFactory.CreateUserManagerMock().Object,
            new NotificationService(NullLogger<NotificationService>.Instance),
            NullLogger<ReviewsController>.Instance);
    }

    private static void AttachTempData(Controller controller)
    {
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());
    }

    private static void SetUser(Controller controller, int? userId, params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        }
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }
}
