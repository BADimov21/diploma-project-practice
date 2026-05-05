using HireMe.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HireMe.Tests.Security;

/// <summary>
/// Security-focused tests validating authorization and anti-forgery attributes.
/// Tests verify that controllers and actions enforce proper security attributes.
/// </summary>
/// <remarks>
/// These tests validate:
/// - Controllers require [Authorize] attribute to prevent unauthorized access
/// - Role-based access control is enforced on sensitive operations
/// - Anti-forgery (CSRF) protection is applied to state-changing actions
/// - No security attributes are accidentally removed during refactoring
/// 
/// Uses reflection to inspect attributes at compile-time to catch security issues early.
/// </remarks>
public class SecurityTests
{
    /// <summary>
    /// Verifies the applications controller requires authentication.
    /// </summary>
    /// <remarks>
    /// This test ensures ApplicationsController cannot be accessed by anonymous users.
    /// The [Authorize] attribute should be applied at the class level, protecting all actions
    /// unless explicitly overridden with [AllowAnonymous].
    /// </remarks>
    [Fact]
    public void ApplicationsController_ShouldRequireAuthorization()
    {
        // Arrange & Act: Use reflection to get the Authorize attribute from the controller class
        var attr = typeof(ApplicationsController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        // Assert: Authorize attribute should be present on the class
        Assert.NotNull(attr);
    }

    /// <summary>
    /// Verifies analytics is restricted to HR and Admin roles.
    /// </summary>
    /// <remarks>
    /// Analytics endpoint should only be accessible to HR and Admin users.
    /// This test verifies the [Authorize(Roles = "HR,Admin")] attribute is properly set,
    /// preventing Candidates from accessing sensitive hiring metrics.
    /// </remarks>
    [Fact]
    public void AnalyticsController_ShouldBeRestrictedToHrAndAdmin()
    {
        // Arrange & Act: Get the Authorize attribute from AnalyticsController
        var attr = typeof(AnalyticsController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        // Assert: Attribute should require "HR,Admin" roles
        Assert.NotNull(attr);
        Assert.Equal("HR,Admin", attr!.Roles);
    }

    /// <summary>
    /// Verifies state-changing action has CSRF protection.
    /// </summary>
    /// <remarks>
    /// The UpdateStatus action modifies application status (state change), so it must be protected
    /// with [ValidateAntiForgeryToken] to prevent Cross-Site Request Forgery (CSRF) attacks.
    /// 
    /// This test uses reflection to verify the anti-forgery attribute is present at compile-time,
    /// catching potential security issues if the attribute is accidentally removed.
    /// </remarks>
    [Fact]
    public void UpdateStatus_Action_ShouldHaveAntiForgeryProtection()
    {
        // Arrange & Act: Use reflection to find the UpdateStatus method and check its attributes
        var method = typeof(ApplicationsController)
            .GetMethod(nameof(ApplicationsController.UpdateStatus), new[] { typeof(int), typeof(HireMe.DomainModel.Enums.ApplicationStatus) });

        Assert.NotNull(method);

        // Assert: ValidateAntiForgeryToken attribute should be present to protect against CSRF
        var hasAntiForgery = method!.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true).Any();
        Assert.True(hasAntiForgery);
    }
}
