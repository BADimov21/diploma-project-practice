using System.Security.Claims;
using HireMe.BusinessLogic.Services;
using HireMe.Persistence.Data.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="CurrentUserService"/> using the Arrange-Act-Assert pattern.
/// </summary>
public class CurrentUserServiceTests
{
    /// <summary>
    /// Verifies claim-based properties are read correctly from HttpContext.
    /// </summary>
    [Fact]
    public void Properties_ShouldReadClaimsFromHttpContext()
    {
        // Arrange
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "42"),
            new Claim(ClaimTypes.Email, "user@test.local"),
            new Claim(ClaimTypes.Name, "Test User"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "TestAuth");

        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        var service = new CurrentUserService(accessor, userManager.Object);

        // Act
        var userId = service.UserId;
        var email = service.Email;
        var fullName = service.FullName;
        var isAdmin = service.IsInRole("Admin");

        // Assert
        Assert.Equal(42, userId);
        Assert.Equal("user@test.local", email);
        Assert.Equal("Test User", fullName);
        Assert.True(isAdmin);
    }
}
