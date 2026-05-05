using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.DTOs.RequestDTOs.Auth;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Additional tests for uncovered authentication service branches.
/// </summary>
public class AuthServiceCoverageTests
{
    /// <summary>
    /// Verifies login fails when user does not exist.
    /// </summary>
    /// <remarks>
    /// This test validates login error handling for non-existent users:
    /// - Should not throw when user email not found
    /// - Should return unsuccessful result with error message
    /// - Prevents information disclosure (no "user not found" vs "wrong password" distinction)
    /// </remarks>
    [Fact]
    public async Task LoginAsync_ShouldFail_WhenUserNotFound()
    {
        // Arrange: Mock UserManager returning no user
        using var db = TestDbFactory.CreateInMemoryContext();
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("missing@test.local")).ReturnsAsync((ApplicationUser?)null);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act: Attempt login with non-existent email
        var result = await service.LoginAsync(new LoginRequest { Email = "missing@test.local", Password = "x", RememberMe = false });

        // Assert: Should fail gracefully
        Assert.False(result.Success);
    }

    /// <summary>
    /// Verifies password change returns user-not-found error for invalid user id.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ShouldFail_WhenUserMissing()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByIdAsync("999")).ReturnsAsync((ApplicationUser?)null);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var result = await service.ChangePasswordAsync(999, new ChangePasswordRequest
        {
            CurrentPassword = "old",
            NewPassword = "NewPassw0rd!"
        });

        // Assert
        Assert.False(result.Success);
    }

    /// <summary>
    /// Verifies get user by id returns null when identity user is not found.
    /// </summary>
    [Fact]
    public async Task GetUserByIdAsync_ShouldReturnNull_WhenNotFound()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();
        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByIdAsync("123")).ReturnsAsync((ApplicationUser?)null);

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var user = await service.GetUserByIdAsync(123);

        // Assert
        Assert.Null(user);
    }

    /// <summary>
    /// Verifies login returns lockout-specific error when sign-in result is locked out.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldReturnLockedOutError_WhenSignInIsLockedOut()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("locked@test.local"))
            .ReturnsAsync(new ApplicationUser
            {
                Id = 10,
                UserName = "locked@test.local",
                Email = "locked@test.local",
                FullName = "Locked User",
                IsActive = true
            });

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager
            .Setup(m => m.PasswordSignInAsync("locked@test.local", "Passw0rd!", false, true))
            .ReturnsAsync(SignInResult.LockedOut);

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "locked@test.local",
            Password = "Passw0rd!",
            RememberMe = false
        });

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Errors);
        Assert.Contains(result.Errors!, e => e.Contains("заключен", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Verifies login returns not-allowed-specific error when sign-in result is not allowed.
    /// </summary>
    [Fact]
    public async Task LoginAsync_ShouldReturnNotAllowedError_WhenSignInIsNotAllowed()
    {
        // Arrange
        using var db = TestDbFactory.CreateInMemoryContext();

        var userManager = MockIdentityFactory.CreateUserManagerMock();
        userManager.Setup(m => m.FindByEmailAsync("notallowed@test.local"))
            .ReturnsAsync(new ApplicationUser
            {
                Id = 11,
                UserName = "notallowed@test.local",
                Email = "notallowed@test.local",
                FullName = "Not Allowed User",
                IsActive = true
            });

        var signInManager = MockIdentityFactory.CreateSignInManagerMock(userManager.Object);
        signInManager
            .Setup(m => m.PasswordSignInAsync("notallowed@test.local", "Passw0rd!", true, true))
            .ReturnsAsync(SignInResult.NotAllowed);

        var roleManager = MockIdentityFactory.CreateRoleManagerMock();
        var service = new AuthService(userManager.Object, signInManager.Object, roleManager.Object, db);

        // Act
        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "notallowed@test.local",
            Password = "Passw0rd!",
            RememberMe = true
        });

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Errors);
        Assert.Contains(result.Errors!, e => e.Contains("не е разрешен", StringComparison.OrdinalIgnoreCase));
    }
}
