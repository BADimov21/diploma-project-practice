using HireMe.BusinessLogic.Services;
using HireMe.DomainModel.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace HireMe.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="NotificationService"/> using the Arrange-Act-Assert pattern.
/// </summary>
public class NotificationServiceTests
{
    /// <summary>
    /// Verifies new application notification payload.
    /// </summary>
    [Fact]
    public void CreateNewApplicationNotification_ShouldGenerateExpectedMessage()
    {
        // Arrange
        var service = new NotificationService(NullLogger<NotificationService>.Instance);

        // Act
        var notification = service.CreateNewApplicationNotification(10, "Ivan Ivanov", "Backend Developer");

        // Assert
        Assert.Equal(NotificationType.NewApplication, notification.Type);
        Assert.Contains("кандидатства", notification.Message);
        Assert.Equal("/Applications/Details/10", notification.Link);
    }

    /// <summary>
    /// Verifies status changed notification content for interview status.
    /// </summary>
    [Fact]
    public void CreateStatusChangedNotification_ShouldContainInterviewText()
    {
        // Arrange
        var service = new NotificationService(NullLogger<NotificationService>.Instance);

        // Act
        var notification = service.CreateStatusChangedNotification(3, ApplicationStatus.Interview, "QA Engineer");

        // Assert
        Assert.Equal(NotificationType.ApplicationStatusChanged, notification.Type);
        Assert.Contains("Поканени сте на интервю", notification.Message);
    }

    /// <summary>
    /// Verifies interview scheduling notification payload.
    /// </summary>
    [Fact]
    public void CreateInterviewScheduledNotification_ShouldGenerateExpectedLink()
    {
        // Arrange
        var service = new NotificationService(NullLogger<NotificationService>.Instance);

        // Act
        var notification = service.CreateInterviewScheduledNotification(11, DateTime.UtcNow, "DevOps Engineer");

        // Assert
        Assert.Equal(NotificationType.InterviewScheduled, notification.Type);
        Assert.Equal("/Interviews/Details/11", notification.Link);
    }

    /// <summary>
    /// Verifies review notification payload.
    /// </summary>
    [Fact]
    public void CreateReviewNotification_ShouldIncludeScore()
    {
        // Arrange
        var service = new NotificationService(NullLogger<NotificationService>.Instance);

        // Act
        var notification = service.CreateReviewNotification(7, 9.5, "QA Engineer");

        // Assert
        Assert.Equal(NotificationType.ApplicationReviewed, notification.Type);
        Assert.Contains("9.5", notification.Message);
    }

    /// <summary>
    /// Verifies new job notification payload.
    /// </summary>
    [Fact]
    public void CreateNewJobNotification_ShouldReturnJobLink()
    {
        // Arrange
        var service = new NotificationService(NullLogger<NotificationService>.Instance);

        // Act
        var notification = service.CreateNewJobNotification(22, "Platform Engineer");

        // Assert
        Assert.Equal(NotificationType.NewJobPosition, notification.Type);
        Assert.Equal("/JobPositions/Details/22", notification.Link);
    }
}
