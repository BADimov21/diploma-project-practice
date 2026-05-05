using HireMe.DomainModel.DTOs.ResponseDTOs.Notifications;
using HireMe.DomainModel.Enums;
using HireMe.Infrastructure.Contracts;
using Microsoft.Extensions.Logging;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for generating notification messages for frontend display.
/// Implements the automatic notification algorithm from thesis requirements.
/// No database persistence - notifications are generated on-demand for immediate display.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;

    /// <summary>
    /// Initializes a new instance of the NotificationService with logger.
    /// </summary>
    /// <param name="logger">Logger for tracking notification generation.</param>
    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Creates a notification message for a new job application.
    /// </summary>
    /// <param name="applicationId">The ID of the application.</param>
    /// <param name="candidateName">The full name of the candidate.</param>
    /// <param name="jobTitle">The title of the job position.</param>
    /// <returns>Notification message object for frontend display.</returns>
    public NotificationMessage CreateNewApplicationNotification(int applicationId, string candidateName, string jobTitle)
    {
        _logger.LogInformation("Creating new application notification for application {ApplicationId}", applicationId);
        
        return new NotificationMessage
        {
            Type = NotificationType.NewApplication,
            Title = "Нова получена кандидатура",
            Message = $"{candidateName} кандидатства за {jobTitle}",
            Link = $"/Applications/Details/{applicationId}"
        };
    }

    /// <summary>
    /// Creates a notification message when an application status changes.
    /// </summary>
    /// <param name="applicationId">The ID of the application.</param>
    /// <param name="newStatus">The new status of the application.</param>
    /// <param name="jobTitle">The title of the job position.</param>
    /// <returns>Notification message object with status-specific information.</returns>
    public NotificationMessage CreateStatusChangedNotification(int applicationId, ApplicationStatus newStatus, string jobTitle)
    {
        _logger.LogInformation("Creating status changed notification for application {ApplicationId} with new status {Status}",
            applicationId, newStatus);

        var statusMessages = new Dictionary<ApplicationStatus, string>
        {
            { ApplicationStatus.Screening, "Кандидатурата ви се разглежда." },
            { ApplicationStatus.Interview, "Поканени сте на интервю." },
            { ApplicationStatus.TechnicalTest, "Завършете техническото задание." },
            { ApplicationStatus.Offer, "Поздравления! Получихте оферта!" },
            { ApplicationStatus.Hired, "Добре дошли! Кандидатурата ви е приета." },
            { ApplicationStatus.Rejected, "Кандидатурата ви е неодобрена за тази позиция." }
        };

        var statusNames = new Dictionary<ApplicationStatus, string>
        {
            { ApplicationStatus.Applied, "Подаден" },
            { ApplicationStatus.Screening, "Проверка" },
            { ApplicationStatus.Interview, "Интервю" },
            { ApplicationStatus.TechnicalTest, "Технически тест" },
            { ApplicationStatus.Offer, "Оферта" },
            { ApplicationStatus.Hired, "Нает" },
            { ApplicationStatus.Rejected, "Неодобрен" }
        };

        return new NotificationMessage
        {
            Type = NotificationType.ApplicationStatusChanged,
            Title = $"Вашата кандидатура за {jobTitle} бе обновена.",
            Message = statusMessages.GetValueOrDefault(newStatus, "Статусът на кандидатурата ви е актуализиран"),
            Link = $"/Applications/Details/{applicationId}"
        };
    }

    /// <summary>
    /// Creates a notification message for a scheduled interview.
    /// </summary>
    /// <param name="interviewId">The ID of the interview.</param>
    /// <param name="scheduledAt">The date and time of the interview.</param>
    /// <param name="jobTitle">The title of the job position.</param>
    /// <returns>Notification message object with interview details.</returns>
    public NotificationMessage CreateInterviewScheduledNotification(int interviewId, DateTime scheduledAt, string jobTitle)
    {
        _logger.LogInformation("Creating interview scheduled notification for interview {InterviewId}", interviewId);

        return new NotificationMessage
        {
            Type = NotificationType.InterviewScheduled,
            Title = "Интервю насрочено",
            Message = $"Интервюто ви за {jobTitle} е насрочено за {scheduledAt:dd MMMM yyyy 'в' HH:mm}",
            Link = $"/Interviews/Details/{interviewId}"
        };
    }

    /// <summary>
    /// Creates a notification message when an application receives a review.
    /// </summary>
    /// <param name="applicationId">The ID of the application.</param>
    /// <param name="score">The review score (0-10).</param>
    /// <param name="jobTitle">The title of the job position.</param>
    /// <returns>Notification message object with review information.</returns>
    public NotificationMessage CreateReviewNotification(int applicationId, double score, string jobTitle)
    {
        _logger.LogInformation("Creating review notification for application {ApplicationId} with score {Score}",
            applicationId, score);

        return new NotificationMessage
        {
            Type = NotificationType.ApplicationReviewed,
            Title = "Кандидатура прегледана",
            Message = $"Кандидатурата ви за {jobTitle} е прегледана (Оценка: {score}/10)",
            Link = $"/Applications/Details/{applicationId}"
        };
    }

    /// <summary>
    /// Creates a notification message for a new job position opening.
    /// </summary>
    /// <param name="jobPositionId">The ID of the job position.</param>
    /// <param name="jobTitle">The title of the job position.</param>
    /// <returns>Notification message object for new job posting.</returns>
    public NotificationMessage CreateNewJobNotification(int jobPositionId, string jobTitle)
    {
        _logger.LogInformation("Creating new job position notification for job {JobPositionId}", jobPositionId);

        return new NotificationMessage
        {
            Type = NotificationType.NewJobPosition,
            Title = "Нова работна позиция публикувана",
            Message = $"'{jobTitle}' е вече активна и приема кандидатури",
            Link = $"/JobPositions/Details/{jobPositionId}"
        };
    }
}
