using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Skills;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Branch-focused tests for SkillsController to improve web-layer coverage.
/// </summary>
public class SkillsControllerBranchCoverageTests
{
    [Fact]
    public void Create_Get_ShouldReturnEmptyViewModel()
    {
        var service = new Mock<ISkillService>();
        var controller = CreateController(service.Object);

        var result = controller.Create();

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CreateSkillViewModel>(view.Model);
    }

    [Fact]
    public void Create_Post_ShouldReturnView_WhenModelInvalid()
    {
        var service = new Mock<ISkillService>();
        var controller = CreateController(service.Object);
        controller.ModelState.AddModelError("Name", "Required");

        var result = controller.Create(new CreateSkillViewModel());

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void Create_Post_ShouldRedirect_WhenSkillResolved()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.GetOrCreate("C#")).Returns(1);
        service.Setup(x => x.Get(1)).Returns(new List<SkillResponse>
        {
            new() { Id = 1, Name = "C#" }
        }.AsQueryable());

        var controller = CreateController(service.Object);

        var result = controller.Create(new CreateSkillViewModel { Name = "C#" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Create_Post_ShouldReturnView_WhenServiceThrows()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.GetOrCreate(It.IsAny<string>())).Throws(new InvalidOperationException("boom"));

        var controller = CreateController(service.Object);

        var result = controller.Create(new CreateSkillViewModel { Name = "C#" });

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<CreateSkillViewModel>(view.Model);
    }

    [Fact]
    public void Edit_Get_ShouldRedirect_WhenSkillMissing()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.Get(999)).Returns(Enumerable.Empty<SkillResponse>().AsQueryable());

        var controller = CreateController(service.Object);

        var result = controller.Edit(999);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Edit_Post_ShouldRedirect_WhenIdMismatch()
    {
        var service = new Mock<ISkillService>();
        var controller = CreateController(service.Object);

        var result = controller.Edit(1, new EditSkillViewModel { Id = 2, Name = "X" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Edit_Post_ShouldRedirect_WhenServiceReturnsFalse()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.Edit(1, It.IsAny<HireMe.DomainModel.DTOs.RequestDTOs.Skills.UpdateSkillRequest>())).Returns(false);

        var controller = CreateController(service.Object);

        var result = controller.Edit(1, new EditSkillViewModel { Id = 1, Name = "Updated" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Delete_ShouldRedirectWithError_WhenSkillMissing()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.Get(1)).Returns(Enumerable.Empty<SkillResponse>().AsQueryable());

        var controller = CreateController(service.Object);

        var result = controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Delete_ShouldRedirectWithSuccess_WhenDeletionSucceeds()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.Get(1)).Returns(new List<SkillResponse>
        {
            new() { Id = 1, Name = "C#" }
        }.AsQueryable());
        service.Setup(x => x.Delete(1)).Returns(true);

        var controller = CreateController(service.Object);

        var result = controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public void Delete_ShouldRedirectWithError_WhenDeletionFails()
    {
        var service = new Mock<ISkillService>();
        service.Setup(x => x.Get(1)).Returns(new List<SkillResponse>
        {
            new() { Id = 1, Name = "C#" }
        }.AsQueryable());
        service.Setup(x => x.Delete(1)).Returns(false);

        var controller = CreateController(service.Object);

        var result = controller.Delete(1);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
    }

    private static SkillsController CreateController(ISkillService service)
    {
        var controller = new SkillsController(service, NullLogger<SkillsController>.Instance)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
        };

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        return controller;
    }
}
