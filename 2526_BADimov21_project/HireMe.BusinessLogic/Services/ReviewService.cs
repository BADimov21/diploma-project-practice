using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Reviews;
using HireMe.DomainModel.DTOs.ResponseDTOs.Reviews;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing application reviews and assessments.
/// Tracks reviewers, scores (0-10), comments, and review dates.
/// </summary>
public partial class ReviewService : IReviewService
{
    private readonly HireMeDbContext _db;
    private readonly ICurrentUserService _currentUserService;

    public ReviewService(HireMeDbContext db, ICurrentUserService currentUserService)
    {
        _db = db;
        _currentUserService = currentUserService;
    }

    public IQueryable<ReviewResponse> GetFiltered(BaseFilter<ReviewFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(query);
    }

    public IQueryable<ReviewResponse> GetAll(BaseFilter<ReviewFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(ApplyPagination(query, filters.Page, filters.PageSize));
    }

    public IQueryable<ReviewResponse> Get(int id)
    {
        return ApplyMapping(GetAllFromDatabase().Where(r => r.Id == id));
    }

    public int Add(CreateReviewRequest dto)
    {
        // Verify that there is at least one interview for this application
        var hasInterview = _db.Interviews.Any(i => i.ApplicationId == dto.ApplicationId);

        if (!hasInterview)
        {
            throw new InvalidOperationException("На тази кандидатура няма насрочено интервю. Не може да се добави ревю без интервю.");
        }

        var hasCompletedInterview = _db.Interviews.Any(i => i.ApplicationId == dto.ApplicationId && i.CompletedAt.HasValue);
        if (!hasCompletedInterview)
        {
            throw new InvalidOperationException("Интервюто на тази кандидатура не е отбелязано като завършено. Не може да се добави ревю на недовършено интервю.");
        }

        var review = new ApplicationReview
        {
            ApplicationId = dto.ApplicationId,
            ReviewerId = _currentUserService.UserId ?? 1, // Fallback to 1 if not authenticated
            Score = dto.Score,
            Comment = dto.Comment,
            ReviewedAt = DateTime.Now
        };

        _db.ApplicationReviews.Add(review);
        _db.SaveChanges();

        return review.Id;
    }

    public bool Edit(int id, UpdateReviewRequest dto)
    {
        try
        {
            // Find the existing review
            var review = _db.ApplicationReviews.Find(id);
                
            if (review is null)
            {
                return false;
            }

            // Update the properties
            review.Score = dto.Score ?? review.Score;
            review.Comment = dto.Comment;
            
            // SaveChanges will automatically detect the changes
            var changes = _db.SaveChanges();
            return changes > 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public bool Delete(int id)
    {
        var review = GetAllFromDatabase().Where(r => r.Id == id).SingleOrDefault();
        if (review is null)
        {
            return false;
        }

        _db.ApplicationReviews.Remove(review);
        return _db.SaveChanges() > 0;
    }

}
