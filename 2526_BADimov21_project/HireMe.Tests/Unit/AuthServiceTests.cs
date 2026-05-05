using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.DTOs.RequestDTOs.Auth;
using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="AuthService"/> using the Arrange-Act-Assert pattern.
/// </summary>
public class AuthServiceTests
{
    /// <summary>
    /// Verifies registration fails for existing user email.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ShouldFail_WhenEmailAlreadyExists()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("existing@test.local"))
            .ReturnsAsync(new ApplicationUser { Id = 1, Email = "existing@test.local", FullName = "Existing" });

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);

        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var response = await service.RegisterAsync(new RegisterRequest
        {
            Email = "existing@test.local",
            Password = "Passw0rd!",
            FullName = "New User",
            Role = RegistrationRole.Candidate
        });

        // Assert
        Assert.False(response.Success);
        Assert.NotNull(response.Message);
        var registerMessage = response.Message!;
        Assert.True(
            registerMessage.Contains("already exists", StringComparison.OrdinalIgnoreCase)
            || registerMessage.Contains("вече съществува", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Verifies registration success path including role creation and candidate profile creation.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ShouldSucceed_AndCreateCandidateProfile()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("new@test.local")).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), "Passw0rd!"))
            .Callback<ApplicationUser, string>((u, _) => u.Id = 777)
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), RegistrationRole.Candidate.ToString()))
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string> { "Candidate" });

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        roleManager.Setup(m => m.RoleExistsAsync(RegistrationRole.Candidate.ToString())).ReturnsAsync(false);
        roleManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationRole>())).ReturnsAsync(IdentityResult.Success);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager.Setup(m => m.SignInAsync(It.IsAny<ApplicationUser>(), false, null)).Returns(Task.CompletedTask);

        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var response = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "New Candidate",
            Email = "new@test.local",
            Password = "Passw0rd!",
            ConfirmPassword = "Passw0rd!",
            Role = RegistrationRole.Candidate
        });

        // Assert
        Assert.True(response.Success);
        Assert.Single(db.Candidates);
        Assert.Equal(777, db.Candidates.Single().UserId);
    }

    /// <summary>
    /// Verifies login fails for inactive users.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldFail_WhenUserIsInactive()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("inactive@test.local"))
            .ReturnsAsync(new ApplicationUser
            {
                Id = 9,
                UserName = "inactive@test.local",
                Email = "inactive@test.local",
                FullName = "Inactive User",
                IsActive = false
            });

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);

        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "inactive@test.local",
            Password = "Passw0rd!",
            RememberMe = false
        });

        // Assert
        Assert.False(response.Success);
        Assert.NotNull(response.Message);
        var loginMessage = response.Message!;
        Assert.True(
            loginMessage.Contains("deactivated", StringComparison.OrdinalIgnoreCase)
            || loginMessage.Contains("деактивиран", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Verifies successful login response for active user.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldSucceed_WhenCredentialsAreValid()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var user = new ApplicationUser
        {
            Id = 11,
            UserName = "active@test.local",
            Email = "active@test.local",
            FullName = "Active User",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("active@test.local")).ReturnsAsync(user);
        userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "HR" });

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager.Setup(m => m.PasswordSignInAsync("active@test.local", "Passw0rd!", true, true))
            .ReturnsAsync(SignInResult.Success);

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();

        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "active@test.local",
            Password = "Passw0rd!",
            RememberMe = true
        });

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(response.User);
        Assert.Contains("HR", response.User!.Roles);
    }

    /// <summary>
    /// Verifies logout returns successful response.
    /// </summary>
    [Fact]
    public async Task LogoutAsync_ShouldReturnSuccess()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);

        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var response = await service.LogoutAsync();

        // Assert
        Assert.True(response.Success);
        Assert.Contains("Logged out", response.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies successful password change for existing user.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldSucceed_WhenUserExists()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var user = new ApplicationUser { Id = 5, Email = "user@test.local", FullName = "User", IsActive = true };
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByIdAsync("5")).ReturnsAsync(user);
        userManager.Setup(m => m.ChangePasswordAsync(user, "OldPass1!", "NewPass1!"))
            .ReturnsAsync(IdentityResult.Success);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var result = await service.ChangePasswordAsync(5, new ChangePasswordRequest
        {
            CurrentPassword = "OldPass1!",
            NewPassword = "NewPass1!",
            ConfirmNewPassword = "NewPass1!"
        });

        // Assert
        Assert.True(result.Success);
    }

    /// <summary>
    /// Verifies current user information can be resolved from identity context.
    /// </summary>
    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnUserInfo_WhenIdentityContainsUser()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var user = new ApplicationUser
        {
            Id = 99,
            Email = "current@test.local",
            FullName = "Current User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);
        userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Admin" });

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var current = await service.GetCurrentUserAsync();

        // Assert
        Assert.NotNull(current);
        Assert.Equal("current@test.local", current!.Email);
        Assert.Contains("Admin", current.Roles);
    }
}

/// <summary>
/// Factory for mocked ASP.NET Core Identity services used in authentication tests.
/// </summary>
internal static class MockIdentityFactory
{
    public static Mock<UserManager<ApplicationUser>> CreateUserManagerMock()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);
    }

    public static Mock<RoleManager<ApplicationRole>> CreateRoleManagerMock()
    {
        var roleStore = new Mock<IRoleStore<ApplicationRole>>();
        return new Mock<RoleManager<ApplicationRole>>(
            roleStore.Object,
            null!,
            null!,
            null!,
            null!);
    }

    public static Mock<SignInManager<ApplicationUser>> CreateSignInManagerMock(UserManager<ApplicationUser> userManager)
    {
        var contextAccessor = new Mock<IHttpContextAccessor>();
        contextAccessor.Setup(x => x.HttpContext).Returns(new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        });

        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();

        return new Mock<SignInManager<ApplicationUser>>(
            userManager,
            contextAccessor.Object,
            claimsFactory.Object,
            null!,
            null!,
            null!,
            null!);
    }
}
