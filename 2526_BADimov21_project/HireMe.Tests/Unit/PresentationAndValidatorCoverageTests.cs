using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.DTOs.Common;
using HireMe.DomainModel.Validators;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using HireMe.Web.Controllers;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using CustomEmailAddressAttribute = HireMe.DomainModel.Validators.EmailAddressAttribute;
using CustomPhoneNumberAttribute = HireMe.DomainModel.Validators.PhoneNumberAttribute;

namespace HireMe.Tests.Unit;

/// <summary>
/// Additional coverage tests for web presentation layer and domain validators.
/// </summary>
public class PresentationAndValidatorCoverageTests
{
    [Fact]
    public async Task UsersController_Index_ShouldApplySearchAndRoleFilter()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var adminRole = new ApplicationRole { Id = 1, Name = "Admin", NormalizedName = "ADMIN" };
        var hrRole = new ApplicationRole { Id = 2, Name = "HR", NormalizedName = "HR" };
        db.Roles.AddRange(adminRole, hrRole);

        var u1 = new ApplicationUser { Id = 1, FullName = "Admin User", UserName = "admin@test.local", NormalizedUserName = "ADMIN@TEST.LOCAL", Email = "admin@test.local", NormalizedEmail = "ADMIN@TEST.LOCAL", CreatedAt = DateTime.UtcNow };
        var u2 = new ApplicationUser { Id = 2, FullName = "Hr User", UserName = "hr@test.local", NormalizedUserName = "HR@TEST.LOCAL", Email = "hr@test.local", NormalizedEmail = "HR@TEST.LOCAL", CreatedAt = DateTime.UtcNow };
        db.Users.AddRange(u1, u2);
        db.UserRoles.AddRange(
            new IdentityUserRole<int> { UserId = 1, RoleId = 1 },
            new IdentityUserRole<int> { UserId = 2, RoleId = 2 });
        db.SaveChanges();

        var userStore = new UserStore<ApplicationUser, ApplicationRole, HireMe.Persistence.Data.Context.HireMeDbContext, int>(db);
        var userManager = new UserManager<ApplicationUser>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            new List<IUserValidator<ApplicationUser>>(),
            new List<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);

        var controller = new UsersController(userManager, NullLogger<UsersController>.Instance);
        AttachTempData(controller);

        // Act
        var result = await controller.Index("hr", "HR");

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<UsersIndexViewModel>(view.Model);
        Assert.Single(model.Users);
        Assert.Equal("Hr User", model.Users[0].FullName);
    }

    [Fact]
    public async Task UsersController_ToggleBan_ShouldHandleNotFoundAndSelfBan()
    {
        // Arrange
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var controller = new UsersController(userManager.Object, NullLogger<UsersController>.Instance);
        AttachTempData(controller);

        // Act 1: not found
        userManager.Setup(x => x.FindByIdAsync("999")).ReturnsAsync((ApplicationUser?)null);
        var notFound = await controller.ToggleBan(999);

        // Arrange 2: self-ban
        var target = new ApplicationUser { Id = 5, FullName = "Target", Email = "t@test.local" };
        userManager.Setup(x => x.FindByIdAsync("5")).ReturnsAsync(target);
        SetUser(controller, 5, "Admin");
        var selfBan = await controller.ToggleBan(5);

        // Assert
        Assert.IsType<RedirectToActionResult>(notFound);
        Assert.IsType<RedirectToActionResult>(selfBan);
    }

    [Fact]
    public async Task UsersController_ToggleBan_ShouldBanAndUnbanRegularUser()
    {
        // Arrange
        var target = new ApplicationUser { Id = 3, FullName = "Regular", Email = "r@test.local", LockoutEnd = null };
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(x => x.FindByIdAsync("3")).ReturnsAsync(target);
        userManager.Setup(x => x.GetRolesAsync(target)).ReturnsAsync(new List<string> { "Candidate" });
        userManager.Setup(x => x.UpdateAsync(target)).ReturnsAsync(IdentityResult.Success);

        var controller = new UsersController(userManager.Object, NullLogger<UsersController>.Instance);
        SetUser(controller, 1, "Admin");
        AttachTempData(controller);

        // Act: ban
        var banResult = await controller.ToggleBan(3);

        // Arrange unban
        target.LockoutEnd = DateTimeOffset.Now.AddDays(1);
        var unbanResult = await controller.ToggleBan(3);

        // Assert
        Assert.IsType<RedirectToActionResult>(banResult);
        Assert.IsType<RedirectToActionResult>(unbanResult);
    }

    [Fact]
    public void AuthController_LoginGet_AndAccessDenied_ShouldReturnExpectedResults()
    {
        // Arrange
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);
        AttachTempData(controller);

        // Act
        var login = controller.Login("/Home/Index");
        var accessDenied = controller.AccessDenied();

        // Assert
        var view = Assert.IsType<ViewResult>(login);
        var model = Assert.IsType<LoginViewModel>(view.Model);
        Assert.Equal("/Home/Index", model.ReturnUrl);
        var redirect = Assert.IsType<RedirectToActionResult>(accessDenied);
        Assert.Equal("Forbidden", redirect.ActionName);
        Assert.Equal("Error", redirect.ControllerName);
    }

    [Fact]
    public async Task AuthController_ChangeEmail_ShouldHandleInvalidPassword_AndMissingUser()
    {
        // Arrange
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);

        // Act 1: missing user in GET
        userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync((ApplicationUser?)null);
        var getMissing = await controller.ChangeEmail();

        // Act 2: existing user but invalid password in POST
        var user = new ApplicationUser { Id = 7, Email = "old@test.local", FullName = "Old User" };
        userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
        userManager.Setup(x => x.CheckPasswordAsync(user, "wrong")).ReturnsAsync(false);

        var postInvalid = await controller.ChangeEmail(new ChangeEmailViewModel
        {
            CurrentEmail = "old@test.local",
            NewEmail = "new@test.local",
            Password = "wrong"
        });

        // Assert
        Assert.IsType<RedirectToActionResult>(getMissing);
        Assert.IsType<ViewResult>(postInvalid);
    }

    [Fact]
    public async Task AuthController_ChangeEmail_ShouldHandleDuplicateAndSuccess()
    {
        // Arrange
        var user = new ApplicationUser { Id = 7, Email = "old@test.local", FullName = "Old User", UserName = "old@test.local" };
        var duplicate = new ApplicationUser { Id = 8, Email = "new@test.local", FullName = "Dup User", UserName = "new@test.local" };

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
        userManager.Setup(x => x.CheckPasswordAsync(user, "ok")).ReturnsAsync(true);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager.Setup(x => x.RefreshSignInAsync(user)).Returns(Task.CompletedTask);

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);

        // Act 1: duplicate email
        userManager.Setup(x => x.FindByEmailAsync("new@test.local")).ReturnsAsync(duplicate);
        var duplicateResult = await controller.ChangeEmail(new ChangeEmailViewModel
        {
            CurrentEmail = "old@test.local",
            NewEmail = "new@test.local",
            Password = "ok"
        });

        controller.ModelState.Clear();

        // Act 2: success path
        userManager.Setup(x => x.FindByEmailAsync("new2@test.local")).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(x => x.SetEmailAsync(user, "new2@test.local")).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(x => x.SetUserNameAsync(user, "new2@test.local")).ReturnsAsync(IdentityResult.Success);
        var successResult = await controller.ChangeEmail(new ChangeEmailViewModel
        {
            CurrentEmail = "old@test.local",
            NewEmail = "new2@test.local",
            Password = "ok"
        });

        // Assert
        Assert.IsType<ViewResult>(duplicateResult);
        var redirect = Assert.IsType<RedirectToActionResult>(successResult);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public async Task AuthController_LoginPost_ShouldHandleBannedLockedInvalidAndSuccess()
    {
        var user = new ApplicationUser { Id = 1, Email = "user@test.local", UserName = "user@test.local", LockoutEnd = DateTimeOffset.UtcNow.AddYears(20) };
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);

        var model = new LoginViewModel { Email = "user@test.local", Password = "pass", RememberMe = false };

        userManager.Setup(x => x.FindByEmailAsync(model.Email)).ReturnsAsync(user);
        var banned = await controller.Login(model);

        user.LockoutEnd = null;
        signInManager.Setup(x => x.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.LockedOut);
        var locked = await controller.Login(model);

        controller.ModelState.Clear();
        signInManager.Setup(x => x.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);
        var invalid = await controller.Login(model);

        controller.ModelState.Clear();
        signInManager.Setup(x => x.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        var success = await controller.Login(model);

        Assert.IsType<ViewResult>(banned);
        Assert.IsType<ViewResult>(locked);
        Assert.IsType<ViewResult>(invalid);
        Assert.IsType<RedirectToActionResult>(success);
    }

    [Fact]
    public async Task AuthController_Register_ShouldCreateCandidateAndRedirect_OnSuccess()
    {
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var candidateService = new Mock<HireMe.Infrastructure.Contracts.ICandidateService>();

        ApplicationUser? createdUser = null;
        userManager.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), "StrongP@ss1"))
            .Callback<ApplicationUser, string>((u, _) => createdUser = u)
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Candidate"))
            .ReturnsAsync(IdentityResult.Success);
        signInManager.Setup(x => x.SignInAsync(It.IsAny<ApplicationUser>(), false, null))
            .Returns(Task.CompletedTask);

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            candidateService.Object);
        AttachTempData(controller);

        var result = await controller.Register(new RegisterViewModel
        {
            FullName = "Candidate User",
            Email = "candidate@test.local",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1",
            Role = RegistrationRole.Candidate,
            PhoneNumber = null
        });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
        candidateService.Verify(x => x.Add(It.IsAny<HireMe.DomainModel.DTOs.RequestDTOs.Candidates.CreateCandidateRequest>()), Times.Once);
        Assert.NotNull(createdUser);
    }

    [Fact]
    public async Task AuthController_Register_ShouldReturnView_WhenPhoneAlreadyExists()
    {
        using var db = TestDbFactory.CreateInMemoryContext();
        db.Users.Add(new ApplicationUser
        {
            Id = 11,
            Email = "existing@test.local",
            UserName = "existing@test.local",
            NormalizedEmail = "EXISTING@TEST.LOCAL",
            NormalizedUserName = "EXISTING@TEST.LOCAL",
            PhoneNumber = "+359888111222",
            FullName = "Existing User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();

        var userStore = new UserStore<ApplicationUser, ApplicationRole, HireMe.Persistence.Data.Context.HireMeDbContext, int>(db);
        var userManager = new UserManager<ApplicationUser>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            new List<IUserValidator<ApplicationUser>>(),
            new List<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager);
        var candidateService = new Mock<HireMe.Infrastructure.Contracts.ICandidateService>();

        var controller = new AuthController(
            userManager,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            candidateService.Object);
        AttachTempData(controller);

        var result = await controller.Register(new RegisterViewModel
        {
            FullName = "New User",
            Email = "new@test.local",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1",
            Role = RegistrationRole.Candidate,
            PhoneNumber = "+359888111222"
        });

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task AuthController_Register_ShouldReturnView_WhenCreateFailsWithDuplicateEmail()
    {
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(x => x.Users).Returns(new List<ApplicationUser>().AsQueryable());
        userManager.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), "StrongP@ss1"))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Code = "DuplicateUserName", Description = "Duplicate username" },
                new IdentityError { Code = "DuplicateEmail", Description = "Duplicate email" }));

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var candidateService = new Mock<HireMe.Infrastructure.Contracts.ICandidateService>();

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            candidateService.Object);
        AttachTempData(controller);

        var result = await controller.Register(new RegisterViewModel
        {
            FullName = "New User",
            Email = "new@test.local",
            Password = "StrongP@ss1",
            ConfirmPassword = "StrongP@ss1",
            Role = RegistrationRole.Candidate,
            PhoneNumber = null
        });

        Assert.IsType<ViewResult>(result);
        candidateService.Verify(x => x.Add(It.IsAny<HireMe.DomainModel.DTOs.RequestDTOs.Candidates.CreateCandidateRequest>()), Times.Never);
    }

    [Fact]
    public async Task AuthController_Logout_ShouldRedirectHome()
    {
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager.Setup(x => x.SignOutAsync()).Returns(Task.CompletedTask);

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);

        var result = await controller.Logout();

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
    }

    [Fact]
    public async Task AuthController_ChangePassword_ShouldRefreshSignIn_OnSuccess()
    {
        var user = new ApplicationUser { Id = 42, Email = "u@test.local" };
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);

        userManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
        userManager.Setup(x => x.ChangePasswordAsync(user, "old", "NewP@ss1")).ReturnsAsync(IdentityResult.Success);
        signInManager.Setup(x => x.RefreshSignInAsync(user)).Returns(Task.CompletedTask);

        var controller = new AuthController(
            userManager.Object,
            signInManager.Object,
            NullLogger<AuthController>.Instance,
            new Mock<HireMe.Infrastructure.Contracts.ICandidateService>().Object);
        AttachTempData(controller);

        var result = await controller.ChangePassword(new ChangePasswordViewModel
        {
            CurrentPassword = "old",
            NewPassword = "NewP@ss1",
            ConfirmPassword = "NewP@ss1"
        });

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void DomainValidators_ShouldValidateExpectedBranches()
    {
        // Arrange
        var emailAttr = new CustomEmailAddressAttribute();
        var phoneAttr = new CustomPhoneNumberAttribute();
        var fullNameAttr = new FullNameAttribute();
        var strongPassAttr = new StrongPasswordAttribute();

        // Act + Assert email
        AssertValid(emailAttr, "user@example.com");
        AssertInvalid(emailAttr, "userexample.com");
        AssertInvalid(emailAttr, "user@@example.com");

        // Act + Assert phone
        AssertValid(phoneAttr, "+359888123456");
        AssertInvalid(phoneAttr, "123");

        // Act + Assert full name
        AssertValid(fullNameAttr, "Ivan Petrov");
        AssertInvalid(fullNameAttr, "Ivan");
        AssertInvalid(fullNameAttr, "Iv@n Petrov");

        // Act + Assert password
        AssertValid(strongPassAttr, "StrongP@ss1");
        AssertInvalid(strongPassAttr, "weak");
        AssertInvalid(strongPassAttr, "lowercase1!");
        AssertInvalid(strongPassAttr, "UPPERCASE1!");
        AssertInvalid(strongPassAttr, "NoSpecial1");
    }

    [Fact]
    public void CommonDtos_ShouldReturnExpectedFactoryResults()
    {
        // Arrange + Act
        var success = ApiResponse<int>.SuccessResponse(42, "ok");
        var failure = ApiResponse<int>.FailureResponse("bad");

        var validation = ErrorResponse.ValidationError(new Dictionary<string, string[]> { ["field"] = new[] { "e1" } });
        var badRequest = ErrorResponse.BadRequest("x");
        var notFound = ErrorResponse.NotFound("nf");
        var unauthorized = ErrorResponse.Unauthorized();
        var forbidden = ErrorResponse.Forbidden();
        var internalError = ErrorResponse.InternalServerError();

        // Assert
        Assert.True(success.Success);
        Assert.Equal(42, success.Data);
        Assert.False(failure.Success);

        Assert.Equal(400, validation.StatusCode);
        Assert.NotNull(validation.Errors);
        Assert.Equal(400, badRequest.StatusCode);
        Assert.Equal(404, notFound.StatusCode);
        Assert.Equal(401, unauthorized.StatusCode);
        Assert.Equal(403, forbidden.StatusCode);
        Assert.Equal(500, internalError.StatusCode);
    }

    [Fact]
    public void ApplicationDetailsViewModel_HasCurrentUserReviewed_ShouldReflectReviewId()
    {
        // Arrange
        var vm1 = new ApplicationDetailsViewModel { CurrentUserReviewId = null };
        var vm2 = new ApplicationDetailsViewModel { CurrentUserReviewId = 10 };

        // Act + Assert
        Assert.False(vm1.HasCurrentUserReviewed);
        Assert.True(vm2.HasCurrentUserReviewed);
    }

    private static void AttachTempData(Controller controller)
    {
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());
    }

    private static void AssertValid(ValidationAttribute attr, object value)
    {
        var context = new ValidationContext(new object());
        var result = attr.GetValidationResult(value, context);
        Assert.Equal(ValidationResult.Success, result);
    }

    private static void AssertInvalid(ValidationAttribute attr, object value)
    {
        var context = new ValidationContext(new object());
        var result = attr.GetValidationResult(value, context);
        Assert.NotEqual(ValidationResult.Success, result);
    }

    private static void SetUser(Controller controller, int userId, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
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
