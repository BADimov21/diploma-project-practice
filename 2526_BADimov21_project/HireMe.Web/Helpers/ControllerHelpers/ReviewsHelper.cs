using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using HireMe.Web.Models.ViewModels;

namespace HireMe.Web.Controllers;

public partial class ReviewsController
{
    private string GetScoreBadgeClass(int score)
    {
        return score switch
        {
            >= 8 => "bg-success",
            >= 6 => "bg-primary",
            >= 4 => "bg-warning",
            _ => "bg-danger"
        };
    }

    private string GetScoreDescription(int score)
    {
        return score switch
        {
            10 => "Изключителен — отличен кандидат",
            9 => "Отличен — силно препоръчан",
            8 => "Много добър — силен кандидат",
            7 => "Добър — препоръчан",
            6 => "Над средното — за разглеждане",
            5 => "Среден — среща изискванията",
            4 => "Под средното — има бележки",
            3 => "Слаб — сериозни бележки",
            2 => "Много слаб — не се препоръчва",
            1 => "Неприемлив — неодобрен",
            _ => "Неизвестно"
        };
    }

    private bool TryDeleteReview(int reviewId, int currentUserId, out string errorMessage)
    {
        errorMessage = string.Empty;

        var review = GetReview(reviewId);
        if (review is null)
        {
            errorMessage = "Отзивът не е намерен.";
            return false;
        }

        if (review.ReviewerId != currentUserId && !User.IsInRole("Admin"))
        {
            errorMessage = "Нямате права да изтриете този отзив.";
            return false;
        }

        if (User.IsInRole("HR") && !User.IsInRole("Admin"))
        {
            if (!TryEnsureReviewAccess(review.ApplicationId, currentUserId, "Нямате права да изтриете този отзив.", out var accessError))
            {
                errorMessage = accessError;
                return false;
            }
        }

        if (!_reviewService.Delete(reviewId))
        {
            errorMessage = "Неуспешно изтриване на отзива.";
            return false;
        }

        return true;
    }

    private bool TryGetCurrentUserId(out int currentUserId, out string errorMessage)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out currentUserId))
        {
            currentUserId = 0;
            errorMessage = "Не може да се идентифицира потребителят.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    private bool TryEnsureReviewAccess(int applicationId, int currentUserId, string accessDeniedMessage, out string errorMessage)
    {
        var application = _applicationService.Get(applicationId).FirstOrDefault();
        if (application is null)
        {
            errorMessage = "Свързаната кандидатура не е намерена.";
            return false;
        }

        var jobPosition = _jobPositionService.Get(application.JobPositionId).FirstOrDefault();
        if (jobPosition is null || jobPosition.CreatedBy != currentUserId)
        {
            errorMessage = accessDeniedMessage;
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Reviews.ReviewResponse? GetReview(int reviewId)
    {
        return _reviewService.Get(reviewId).FirstOrDefault();
    }

    private ReviewListItemViewModel BuildReviewListItemViewModel(HireMe.DomainModel.DTOs.ResponseDTOs.Reviews.ReviewResponse review, int currentUserId)
    {
        var application = GetApplicationDetails(review.ApplicationId);

        return new ReviewListItemViewModel
        {
            Id = review.Id,
            ApplicationId = review.ApplicationId,
            CandidateName = application?.CandidateName ?? "Unknown",
            JobPositionTitle = application?.JobPositionTitle ?? "N/A",
            ReviewerId = review.ReviewerId,
            ReviewerName = review.ReviewerName,
            Score = review.Score,
            ScoreBadgeClass = GetScoreBadgeClass(review.Score),
            Comment = review.Comment,
            ReviewedAt = review.ReviewedAt,
            CanEdit = review.ReviewerId == currentUserId || User.IsInRole("Admin"),
            CanDelete = review.ReviewerId == currentUserId || User.IsInRole("Admin")
        };
    }

    private ReviewDetailsViewModel BuildReviewDetailsViewModel(
        HireMe.DomainModel.DTOs.ResponseDTOs.Reviews.ReviewResponse review,
        HireMe.DomainModel.DTOs.ResponseDTOs.Applications.ApplicationResponse? applicationDetails,
        ApplicationUser? reviewer,
        int currentUserIdForPermissions)
    {
        return new ReviewDetailsViewModel
        {
            Id = review.Id,
            Score = review.Score,
            ScoreBadgeClass = GetScoreBadgeClass(review.Score),
            ScoreDescription = GetScoreDescription(review.Score),
            Comment = review.Comment,
            ReviewedAt = review.ReviewedAt,
            ReviewerId = review.ReviewerId,
            ReviewerName = review.ReviewerName,
            ReviewerEmail = reviewer?.Email ?? string.Empty,
            ApplicationId = review.ApplicationId,
            CandidateName = applicationDetails?.CandidateName ?? "Unknown",
            CandidateEmail = applicationDetails?.CandidateEmail ?? string.Empty,
            CandidateId = applicationDetails?.CandidateId ?? 0,
            JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A",
            JobPositionId = applicationDetails?.JobPositionId ?? 0,
            ApplicationStatus = applicationDetails?.Status switch
            {
                HireMe.DomainModel.Enums.ApplicationStatus.Applied => "Подаден",
                HireMe.DomainModel.Enums.ApplicationStatus.Screening => "Проверка",
                HireMe.DomainModel.Enums.ApplicationStatus.Interview => "Интервю",
                HireMe.DomainModel.Enums.ApplicationStatus.TechnicalTest => "Технически тест",
                HireMe.DomainModel.Enums.ApplicationStatus.Offer => "Оферта предложена",
                HireMe.DomainModel.Enums.ApplicationStatus.Hired => "Нает",
                HireMe.DomainModel.Enums.ApplicationStatus.Rejected => "Неодобрен",
                _ => applicationDetails?.Status.ToString() ?? "Неизвестен"
            },
            AppliedAt = applicationDetails?.AppliedAt ?? DateTime.MinValue,
            CanEdit = review.ReviewerId == currentUserIdForPermissions || User.IsInRole("Admin"),
            CanDelete = review.ReviewerId == currentUserIdForPermissions || User.IsInRole("Admin")
        };
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Reviews.ReviewResponse? GetExistingReview(int applicationId, int reviewerId)
    {
        return _reviewService.GetAll(new BaseFilter<ReviewFilter>
        {
            Filter = new ReviewFilter
            {
                ApplicationId = applicationId,
                ReviewerId = reviewerId
            }
        }).FirstOrDefault();
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.Applications.ApplicationResponse? GetApplicationDetails(int applicationId)
    {
        return _applicationService.Get(applicationId).FirstOrDefault();
    }

    private void PopulateReviewEditViewModel(EditReviewViewModel model, HireMe.DomainModel.DTOs.ResponseDTOs.Reviews.ReviewResponse review)
    {
        var applicationDetails = GetApplicationDetails(review.ApplicationId);
        model.ApplicationId = review.ApplicationId;
        model.CandidateName = applicationDetails?.CandidateName ?? "Unknown";
        model.JobPositionTitle = applicationDetails?.JobPositionTitle ?? "N/A";
        model.ReviewedAt = review.ReviewedAt;
    }
}
