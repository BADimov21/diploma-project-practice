using HireMe.DomainModel.DTOs.ResponseDTOs.Notifications;
using HireMe.DomainModel.Enums;

namespace HireMe.Infrastructure.Contracts;

/// <summary>
/// Simple notification service for generating pop-up messages (not persisted to database)
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Creates notification message when new application is received
    /// </summary>
    NotificationMessage CreateNewApplicationNotification(int applicationId, string candidateName, string jobTitle);

    /// <summary>
    /// Creates notification message when application status changes
    /// </summary>
    NotificationMessage CreateStatusChangedNotification(int applicationId, ApplicationStatus newStatus, string jobTitle);

    /// <summary>
    /// Creates notification message when interview is scheduled
    /// </summary>
    NotificationMessage CreateInterviewScheduledNotification(int interviewId, DateTime scheduledAt, string jobTitle);

    /// <summary>
    /// Creates notification message when application is reviewed
    /// </summary>
    NotificationMessage CreateReviewNotification(int applicationId, double score, string jobTitle);

    /// <summary>
    /// Creates notification message for new job position
    /// </summary>
    NotificationMessage CreateNewJobNotification(int jobPositionId, string jobTitle);
}
