using HireMe.DomainModel.DTOs.RequestDTOs.Interviews;

namespace HireMe.Web.Controllers;

public partial class InterviewsController
{
    private bool TryCompleteInterview(int interviewId, CompleteInterviewRequest dto, int currentUserId, out string errorMessage)
    {
        errorMessage = string.Empty;

        var interview = GetInterview(interviewId);
        if (interview is null)
        {
            errorMessage = "Интервюто не е намерено.";
            return false;
        }

        if (interview.CompletedAt.HasValue)
        {
            errorMessage = "Интервюто вече е завършено.";
            return false;
        }

        if (User.IsInRole("HR") && !User.IsInRole("Admin"))
        {
            var application = GetApplication(interview.ApplicationId);
            if (application is null)
            {
                errorMessage = "Свързаната кандидатура не е намерена.";
                return false;
            }

            var jobPosition = GetJobPosition(application.JobPositionId);
            if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
            {
                errorMessage = "Нямате права да приключите това интервю.";
                return false;
            }
        }

        return _interviewService.Complete(interviewId, dto) || (errorMessage = "Неуспешно приключване на интервюто.") == string.Empty;
    }

    private bool TryDeleteInterview(int interviewId, int currentUserId, out string errorMessage)
    {
        errorMessage = string.Empty;

        var interview = GetInterview(interviewId);
        if (interview is null)
        {
            errorMessage = "Интервюто не е намерено.";
            return false;
        }

        if (interview.CompletedAt.HasValue)
        {
            errorMessage = "Не може да се изтрие завършено интервю.";
            return false;
        }

        if (User.IsInRole("HR") && !User.IsInRole("Admin"))
        {
            var application = GetApplication(interview.ApplicationId);
            if (application is null)
            {
                errorMessage = "Свързаната кандидатура не е намерена.";
                return false;
            }

            var jobPosition = GetJobPosition(application.JobPositionId);
            if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
            {
                errorMessage = "Нямате права да изтриете това интервю.";
                return false;
            }
        }

        return _interviewService.Delete(interviewId) || (errorMessage = "Неуспешно изтриване на интервюто.") == string.Empty;
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Interviews.InterviewResponse? GetInterview(int interviewId)
    {
        return _interviewService.Get(interviewId).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Applications.ApplicationResponse? GetApplication(int applicationId)
    {
        return _applicationService.Get(applicationId).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions.JobPositionResponse? GetJobPosition(int jobPositionId)
    {
        return _jobPositionService.Get(jobPositionId).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Candidates.CandidateResponse? GetCandidate(int candidateId)
    {
        return _candidateService.Get(candidateId).FirstOrDefault();
    }
}
