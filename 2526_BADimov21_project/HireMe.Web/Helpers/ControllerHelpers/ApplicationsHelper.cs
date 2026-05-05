using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace HireMe.Web.Controllers;

public partial class ApplicationsController
{
    private string GetCurrentUserRole()
    {
        // Normalize the current user's effective role for the UI and permission checks.
        if (User.IsInRole("Admin")) return "Admin";
        if (User.IsInRole("HR")) return "HR";
        if (User.IsInRole("Candidate")) return "Candidate";
        return "Unknown";
    }

    private string GetStatusDisplayName(ApplicationStatus status)
    {
        return status switch
        {
            ApplicationStatus.Applied => "Подаден",
            ApplicationStatus.Screening => "Проверка",
            ApplicationStatus.Interview => "Интервю",
            ApplicationStatus.TechnicalTest => "Технически тест",
            ApplicationStatus.Offer => "Оферта предложена",
            ApplicationStatus.Hired => "Нает",
            ApplicationStatus.Rejected => "Неодобрен",
            _ => status.ToString()
        };
    }

    private string GetStatusBadgeClass(ApplicationStatus status)
    {
        return status switch
        {
            ApplicationStatus.Applied => "bg-primary",
            ApplicationStatus.Screening => "bg-info",
            ApplicationStatus.Interview => "bg-warning",
            ApplicationStatus.TechnicalTest => "bg-secondary",
            ApplicationStatus.Offer => "bg-success",
            ApplicationStatus.Hired => "bg-success",
            ApplicationStatus.Rejected => "bg-danger",
            _ => "bg-secondary"
        };
    }

    private bool TryUpdateApplicationStatus(int id, ApplicationStatus newStatus, int currentUserId, out string errorMessage)
    {
        errorMessage = string.Empty;

        var application = GetApplication(id);
        if (application is null)
        {
            errorMessage = "Кандидатурата не е намерена.";
            return false;
        }

        if (User.IsInRole("HR") && !User.IsInRole("Admin"))
        {
            var jobPosition = GetJobPosition(application.JobPositionId);
            if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
            {
                errorMessage = "Нямате права да актуализирате тази кандидатура.";
                return false;
            }
        }

        var availableTransitions = GetAvailableStatusTransitions(application.Id, application.Status);
        if (!availableTransitions.Contains(newStatus))
        {
            errorMessage = $"Не може да се смени статус от {GetStatusDisplayName(application.Status)} на {GetStatusDisplayName(newStatus)}.";
            return false;
        }

        bool success;
        try
        {
            success = _applicationService.UpdateStatus(id, new UpdateApplicationStatusRequest
            {
                Status = newStatus
            });
        }
        catch (InvalidOperationException ex)
        {
            errorMessage = ex.Message;
            return false;
        }

        if (!success)
        {
            errorMessage = "Неуспешна актуализация на статуса.";
            return false;
        }

        _logger.LogInformation("Application {Id} status changed from {OldStatus} to {NewStatus}",
            id, application.Status, newStatus);

        var statusNotification = _notificationService.CreateStatusChangedNotification(id, newStatus, application.JobPositionTitle);

        try
        {
            var candidate = GetCandidate(application.CandidateId);
            var hubContext = HttpContext.RequestServices.GetService<IHubContext<NotificationHub>>();

            if (candidate is not null && hubContext is not null)
            {
                hubContext.Clients.User(candidate.UserId.ToString())
                    .SendAsync("ReceiveApplicationStatusChangedNotification", new
                    {
                        RecipientUserId = candidate.UserId,
                        statusNotification.Type,
                        statusNotification.Title,
                        statusNotification.Message,
                        statusNotification.Link
                    })
                    .GetAwaiter()
                    .GetResult();
            }
        }
        catch (Exception hubEx)
        {
            _logger.LogWarning(hubEx, "Failed to publish candidate status SignalR notification for application {ApplicationId}", id);
        }

        return true;
    }

    private List<ApplicationStatus> GetAvailableStatusTransitions(int applicationId, ApplicationStatus currentStatus)
    {
        // The workflow is intentionally gated here so invalid jumps cannot bypass review steps.
        var transitions = currentStatus switch
        {
            ApplicationStatus.Applied => new List<ApplicationStatus>
            {
                ApplicationStatus.Screening,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Screening => new List<ApplicationStatus>
            {
                ApplicationStatus.Interview,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Interview => new List<ApplicationStatus>
            {
                ApplicationStatus.TechnicalTest,
                ApplicationStatus.Offer,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.TechnicalTest => new List<ApplicationStatus>
            {
                ApplicationStatus.Offer,
                ApplicationStatus.Interview, // Can go back for another interview
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Offer => new List<ApplicationStatus>
            {
                ApplicationStatus.Hired,
                ApplicationStatus.Rejected
            },
            ApplicationStatus.Hired => new List<ApplicationStatus>(), // Final state
            ApplicationStatus.Rejected => new List<ApplicationStatus>(), // Final state
            _ => new List<ApplicationStatus>()
        };

        if (currentStatus == ApplicationStatus.Interview)
        {
            var hasReview = _reviewService.GetAll(new BaseFilter<ReviewFilter>
            {
                Filter = new ReviewFilter { ApplicationId = applicationId }
            }).Any();

            var interviews = _interviewService.GetAll(new BaseFilter<InterviewFilter>
            {
                Filter = new InterviewFilter { ApplicationId = applicationId }
            }).ToList();

            var hasScheduledInterview = interviews.Any();
            var hasCompletedInterview = interviews.Any(i => i.CompletedAt.HasValue);

            if (!hasReview || !hasScheduledInterview || !hasCompletedInterview)
            {
                // Interview stage is the only place where forward progress depends on review and completion state.
                transitions = transitions
                    .Where(s => s != ApplicationStatus.TechnicalTest && s != ApplicationStatus.Offer)
                    .ToList();
            }
        }

        return transitions;
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Applications.ApplicationResponse? GetApplication(int applicationId)
    {
        return _applicationService.Get(applicationId).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Candidates.CandidateResponse? GetCandidate(int candidateId)
    {
        return _candidateService.Get(candidateId).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Candidates.CandidateResponse? GetCandidateByUserId(int userId)
    {
        return _candidateService.GetAll(new BaseFilter<CandidateFilter>())
            .FirstOrDefault(c => c.UserId == userId);
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions.JobPositionResponse? GetJobPosition(int jobPositionId)
    {
        return _jobPositionService.Get(jobPositionId).FirstOrDefault();
    }
}
