using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;

/// <summary>
/// Response DTO for candidate ranking with calculated scores based on interviews, skills, experience, and education.
/// 
/// Ranking Formula (100 point scale):
/// - Overall Ranking Score = (Interview Review * 40%) + (Skills * 30%) + (Relevant Experience * 20%) + (Education * 10%)
/// 
/// Component Scores:
/// - Experience Score: Position-specific relevant experience score
/// - Skills Score: Weighted percentage of required skills candidate possesses
/// - Education Score: Based on degree level (Doctor=100, Master=90, Bachelor=75, etc.)
/// - Relevant Experience Score: Normalized against 10-year benchmark for specific position
/// </summary>
public class CandidateRankingResponse
{
    /// <summary>
    /// Candidate identifier
    /// </summary>
    public int CandidateId { get; set; }

    /// <summary>
    /// Candidate full name
    /// </summary>
    public string CandidateName { get; set; } = null!;

    /// <summary>
    /// Application ID for this candidate-position pair
    /// </summary>
    public int ApplicationId { get; set; }

    /// <summary>
    /// Overall ranking score (0-100) - weighted combination of all component scores
    /// </summary>
    public double RankingScore { get; set; }

    /// <summary>
    /// Average interview review score (0-100) - mean of all reviews
    /// </summary>
    public double? ReviewScore { get; set; }

    /// <summary>
    /// Most recent interview review score normalized to 0-100 for ranking algorithm
    /// </summary>
    public double? InterviewReviewScore { get; set; }

    /// <summary>
    /// Most recent interview/review score in original 1-10 scale
    /// </summary>
    public double? InterviewReviewRawScore { get; set; }

    /// <summary>
    /// Skills match score (0-100) used by ranking algorithm
    /// </summary>
    public double? SkillMatchScore { get; set; }

    /// <summary>
    /// Number of required skills for the job position
    /// </summary>
    public int RequiredSkillsCount { get; set; }

    /// <summary>
    /// Number of required skills matched by the candidate
    /// </summary>
    public int MatchedSkillsCount { get; set; }

    /// <summary>
    /// Combined experience score (0-100)
    /// Weight in ranking: 20%
    /// </summary>
    public double? ExperienceScore { get; set; }

    /// <summary>
    /// Position-specific relevant experience score (0-100)
    /// Normalized: 0 years = 0%, 10+ years = 100%
    /// </summary>
    public double? RelevantExperienceScore { get; set; }

    /// <summary>
    /// Education level score (0-100)
    /// Doctor: 100', Master: 90, Bachelor: 75, Professional Bachelor: 65, Secondary: 50, Other: 35
    /// Weight in ranking: 10%
    /// </summary>
    public double? EducationScore { get; set; }

    /// <summary>
    /// Education level selected for this application
    /// </summary>
    public string? EducationLevel { get; set; }

    /// <summary>
    /// Years of relevant experience in the specific position (from application form)
    /// </summary>
    public int? RelevantExperienceYears { get; set; }

    /// <summary>
    /// Current application status
    /// </summary>
    public ApplicationStatus Status { get; set; }
}
