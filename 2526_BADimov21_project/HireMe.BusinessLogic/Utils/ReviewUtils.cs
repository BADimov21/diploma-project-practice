using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Reviews;
using HireMe.DomainModel.Filters;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

public partial class ReviewService
{
    private IQueryable<ApplicationReview> ApplyPagination(IQueryable<ApplicationReview> query, int page, int pageSize)
    {
        // Reviews are filtered first, then paged, so totals remain stable.
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<ApplicationReview> ApplyFreeTextSearch(IQueryable<ApplicationReview> query, string text)
    {
        // Search only the reviewer name and review comment because the rest is relational metadata.
        return query
            .Include(r => r.ReviewerNavigation)
            .Where(r => r.ReviewerNavigation.FullName.Contains(text) ||
                        (r.Comment != null && r.Comment.Contains(text)));
    }

    private IQueryable<ReviewResponse> ApplyMapping(IQueryable<ApplicationReview> query)
    {
        return (from review in query
                join reviewer in _db.Users on review.ReviewerId equals reviewer.Id
                select new ReviewResponse
                {
                    Id = review.Id,
                    ApplicationId = review.ApplicationId,
                    ReviewerId = review.ReviewerId,
                    ReviewerName = reviewer.FullName,
                    Score = review.Score,
                    Comment = review.Comment,
                    ReviewedAt = review.ReviewedAt
                });
    }

    private IQueryable<ApplicationReview> ApplyFilters(IQueryable<ApplicationReview> query, ReviewFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (filters.ApplicationIds is { Count: > 0 })
        {
            query = query.Where(r => filters.ApplicationIds.Contains(r.ApplicationId));
        }

        if (filters.ApplicationId is not null)
        {
            query = query.Where(r => r.ApplicationId == filters.ApplicationId);
        }

        if (filters.ReviewerId is not null)
        {
            query = query.Where(r => r.ReviewerId == filters.ReviewerId);
        }

        if (filters.MinScore is not null)
        {
            query = query.Where(r => r.Score >= filters.MinScore);
        }

        if (filters.MaxScore is not null)
        {
            query = query.Where(r => r.Score <= filters.MaxScore);
        }

        if (filters.ReviewedAfter is not null)
        {
            query = query.Where(r => r.ReviewedAt >= filters.ReviewedAfter.Value.Date);
        }

        if (filters.ReviewedBefore is not null)
        {
            query = query.Where(r => r.ReviewedAt < filters.ReviewedBefore.Value.Date.AddDays(1));
        }

        return query;
    }

    private IQueryable<ApplicationReview> BuildFilteredQuery(BaseFilter<ReviewFilter> filters)
    {
        var query = GetAllFromDatabase();

        if (!string.IsNullOrEmpty(filters.FreeTextSearch))
        {
            query = ApplyFreeTextSearch(query, filters.FreeTextSearch);
        }

        return ApplyFilters(query, filters.Filter);
    }

    private IQueryable<ApplicationReview> GetAllFromDatabase()
    {
        return _db.ApplicationReviews.AsQueryable();
    }
}
