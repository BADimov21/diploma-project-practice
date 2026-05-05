using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.DomainModel.Enums;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for ranking and scoring candidates for job positions.
/// Implements weighted scoring algorithms based on skills, experience, and reviews.
/// </summary>
public partial class RankingService : IRankingService
{
    private readonly HireMeDbContext _db;
    private readonly ILogger<RankingService> _logger;

    /// <summary>
    /// Initializes a new instance of the RankingService with database context and logger.
    /// </summary>
    /// <param name="db">The database context for data access.</param>
    /// <param name="logger">Logger for tracking operations and errors.</param>
    public RankingService(HireMeDbContext db, ILogger<RankingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Ranks all candidates who applied for a specific job position using weighted scoring algorithm.
    /// 
    /// Ranking Formula (100 point scale):
    /// Overall Score = (Interview Review × 40%) + (Skills × 30%) + (Relevant Experience × 20%) + (Education × 10%)
    /// 
    /// Component Calculations:
    /// - Interview Review (40%): Most recent review score if available
    /// - Skills (30%): Weighted percentage of required skills candidate possesses
    /// - Relevant Experience (20%): From application form, normalized to 10-year benchmark
    /// - Education (10%): Based on degree level (Doctor=100%, Master=90%, Bachelor=75%, etc.)
    /// </summary>
    /// <param name="jobPositionId">The ID of the job position to rank candidates for.</param>
    /// <returns>Queryable collection of ranked candidates ordered by score descending.</returns>
    /// <exception cref="InvalidOperationException">Thrown when job position does not exist.</exception>
    public IQueryable<CandidateRankingResponse> RankCandidatesForPosition(int jobPositionId)
    {
        try
        {
            _logger.LogInformation("Starting candidate ranking for job position {JobPositionId}", jobPositionId);

            var requiredSkills = _db.JobPositionSkills.Where(jps => jps.JobPositionId == jobPositionId);

            var query = _db.Applications
                .Where(a => a.JobPositionId == jobPositionId)
                .Select(a => new
                {
                    ApplicationId = a.Id,
                    a.CandidateId,
                    CandidateName = a.Candidate.User.FullName,
                    a.Status,
                    a.EducationLevel,
                    a.RelevantExperienceYears,
                    ReviewScore = a.ApplicationReviews.Any()
                        ? (double?)a.ApplicationReviews.Average(r => r.Score) / 10.0
                        : null,
                    InterviewReviewRawScore = a.ApplicationReviews
                        .OrderByDescending(r => r.ReviewedAt)
                        .Select(r => (double?)r.Score)
                        .FirstOrDefault(),
                    InterviewReviewScore = a.ApplicationReviews
                        .OrderByDescending(r => r.ReviewedAt)
                        .Select(r => (double?)r.Score)
                        .FirstOrDefault() / 10.0,
                    RequiredSkillsCount = requiredSkills.Count(),
                    MatchedSkillsCount = requiredSkills.Count(rs => _db.CandidateSkills.Any(cs => cs.CandidateId == a.CandidateId && cs.SkillId == rs.SkillId)),
                    SkillMatchScore = requiredSkills.Any()
                        ? (requiredSkills.Any(rs => rs.Weight != null)
                            ? (double)(requiredSkills.Where(rs => _db.CandidateSkills.Any(cs => cs.CandidateId == a.CandidateId && cs.SkillId == rs.SkillId))
                                .Sum(rs => rs.Weight ?? 0.5m) / requiredSkills.Sum(rs => rs.Weight ?? 0.5m))
                            : (double)requiredSkills.Count(rs => _db.CandidateSkills.Any(cs => cs.CandidateId == a.CandidateId && cs.SkillId == rs.SkillId)) / requiredSkills.Count())
                        : 0,
                    ResolvedEducationLevel = a.EducationLevel ?? _db.CandidateEducations
                        .Where(e => e.CandidateId == a.CandidateId)
                        .OrderByDescending(e => e.Degree.ToLower().Contains("доктор") ? 5 :
                            e.Degree.ToLower().Contains("магист") ? 4 :
                            e.Degree.ToLower().Contains("професионален") && e.Degree.ToLower().Contains("бакалав") ? 2 :
                            e.Degree.ToLower().Contains("бакалав") ? 3 :
                            e.Degree.ToLower().Contains("средно") ? 1 : 0)
                        .ThenByDescending(e => e.Degree)
                        .Select(e => e.Degree)
                        .FirstOrDefault()
                })
                .Select(app => new CandidateRankingResponse
                {
                    CandidateId = app.CandidateId,
                    CandidateName = app.CandidateName,
                    ApplicationId = app.ApplicationId,
                    RankingScore = Math.Round((
                        ((app.InterviewReviewScore ?? 0) * 0.40) +
                        (app.SkillMatchScore * 0.30) +
                        (Math.Min(1.0, (double)(app.RelevantExperienceYears ?? 0) / 10.0) * 0.20) +
                        (GetEducationScore(app.ResolvedEducationLevel) * 0.10)
                    ) * 100, 2),
                    ReviewScore = app.ReviewScore.HasValue ? Math.Round(app.ReviewScore.Value * 100, 2) : null,
                    InterviewReviewScore = app.InterviewReviewScore.HasValue ? Math.Round(app.InterviewReviewScore.Value * 100, 2) : null,
                    InterviewReviewRawScore = app.InterviewReviewRawScore,
                    SkillMatchScore = Math.Round(app.SkillMatchScore * 100, 2),
                    RequiredSkillsCount = app.RequiredSkillsCount,
                    MatchedSkillsCount = app.MatchedSkillsCount,
                    ExperienceScore = Math.Round(Math.Min(1.0, (double)(app.RelevantExperienceYears ?? 0) / 10.0) * 100, 2),
                    RelevantExperienceScore = Math.Round(Math.Min(1.0, (double)(app.RelevantExperienceYears ?? 0) / 10.0) * 100, 2),
                    EducationScore = Math.Round(GetEducationScore(app.ResolvedEducationLevel) * 100, 2),
                    EducationLevel = app.ResolvedEducationLevel,
                    RelevantExperienceYears = app.RelevantExperienceYears,
                    Status = Enum.Parse<ApplicationStatus>(app.Status)
                })
                .OrderByDescending(r => r.RankingScore);

            return query;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ranking candidates for job position {JobPositionId}", jobPositionId);
            throw new InvalidOperationException($"Неуспешно класиране на кандидатите за позиция {jobPositionId}. Вижте вътрешното изключение за подробности.", ex);
        }
    }

}
