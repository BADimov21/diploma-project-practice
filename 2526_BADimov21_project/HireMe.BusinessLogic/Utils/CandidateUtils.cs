using System.ComponentModel.DataAnnotations;
using System.Reflection;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.CandidateEducation;
using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.DomainModel.Filters;
using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HireMe.BusinessLogic.Services;

public partial class CandidateService
{
    private IQueryable<Candidate> ApplyPagination(IQueryable<Candidate> query, int page, int pageSize)
    {
        // Pagination is applied late so filtering and search can still be composed.
        return query.Skip((page - 1) * pageSize).Take(pageSize);
    }

    private IQueryable<Candidate> ApplyFreeTextSearch(IQueryable<Candidate> query, string text)
    {
        // Search spans user data, profile notes, education, and skills.
        return query
            .Include(c => c.User)
            .Where(c => (c.User != null && c.User.FullName != null && c.User.FullName.Contains(text)) ||
                        (c.User != null && c.User.Email != null && c.User.Email.Contains(text)) ||
                        (c.Notes != null && c.Notes.Contains(text)) ||
                        c.CandidateEducations.Any(e =>
                            e.Institution.Contains(text) ||
                            e.Degree.Contains(text) ||
                            (e.FieldOfStudy != null && e.FieldOfStudy.Contains(text))) ||
                        c.CandidateSkills.Any(cs => cs.Skill.Name.Contains(text)));
    }

    private IQueryable<CandidateResponse> ApplyMapping(IQueryable<Candidate> query)
    {
        // Map the entity graph into a single response projection for the UI.
        return (from candidate in query
                join user in _db.Users on candidate.UserId equals user.Id
                select new CandidateResponse
                {
                    Id = candidate.Id,
                    UserId = candidate.UserId,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Phone = user.PhoneNumber,
                    HasCV = candidate.CVData != null && candidate.CVData.Length > 0,
                    CVFileName = candidate.CVFileName,
                    Notes = candidate.Notes,
                    CreatedAt = candidate.CreatedAt,
                    Skills = (from cs in _db.CandidateSkills
                              join skill in _db.Skills on cs.SkillId equals skill.Id
                              where cs.CandidateId == candidate.Id
                              select new CandidateSkillResponse
                              {
                                  SkillId = skill.Id,
                                  SkillName = skill.Name,
                                  StartedSkillAt = cs.StartedSkillAt,
                                  YearsOfExperience = cs.StartedSkillAt != null
                                      ? (int)DateTime.Now.Subtract(cs.StartedSkillAt.Value).TotalDays / 365
                                      : null
                              }).ToList(),
                    Educations = (from edu in _db.CandidateEducations
                                  where edu.CandidateId == candidate.Id
                                  orderby edu.StartDate descending
                                  select new CandidateEducationResponse
                                  {
                                      Id = edu.Id,
                                      CandidateId = edu.CandidateId,
                                      Institution = edu.Institution,
                                      Degree = edu.Degree,
                                      FieldOfStudy = edu.FieldOfStudy,
                                      StartDate = edu.StartDate,
                                      EndDate = edu.EndDate,
                                      IsCurrentlyEnrolled = edu.IsCurrentlyEnrolled,
                                      Description = edu.Description,
                                      CreatedAt = edu.CreatedAt
                                  }).ToList()
                });
    }

    private IQueryable<Candidate> ApplyFilters(IQueryable<Candidate> query, CandidateFilter? filters)
    {
        if (filters is null)
        {
            return query;
        }

        if (!string.IsNullOrEmpty(filters.Email))
        {
            query = query.Where(c => c.User.Email != null && c.User.Email.Contains(filters.Email));
        }

        if (!string.IsNullOrEmpty(filters.Phone))
        {
            query = query.Where(c => c.User.PhoneNumber != null && c.User.PhoneNumber.Contains(filters.Phone));
        }

        if (filters.MinYearsOfExperience is not null)
        {
            var minDate = DateTime.Now.AddYears(-filters.MinYearsOfExperience.Value);
            query = query.Where(c => c.CandidateSkills.Any(cs =>
                cs.StartedSkillAt != null &&
                cs.StartedSkillAt.Value <= minDate));
        }

        if (filters.MaxYearsOfExperience is not null)
        {
            var maxDate = DateTime.Now.AddYears(-filters.MaxYearsOfExperience.Value);
            query = query.Where(c => c.CandidateSkills.Any(cs =>
                cs.StartedSkillAt != null &&
                cs.StartedSkillAt.Value >= maxDate));
        }

        if (!string.IsNullOrEmpty(filters.Education))
        {
            query = query.Where(c => c.CandidateEducations.Any(e =>
                e.Institution.Contains(filters.Education) ||
                e.Degree.Contains(filters.Education) ||
                (e.FieldOfStudy != null && e.FieldOfStudy.Contains(filters.Education))));
        }

        if (filters.EducationDegree.HasValue)
        {
            // Compare against the stored display value instead of the enum name.
            var degreeName = GetEducationDegreeDisplayName(filters.EducationDegree.Value);
            query = query.Where(c => c.CandidateEducations.Any(e => e.Degree == degreeName));
        }

        if (filters.SkillIds is not null && filters.SkillIds.Any())
        {
            query = query.Where(c => c.CandidateSkills.Any(cs => filters.SkillIds.Contains(cs.SkillId)));
        }

        if (filters.CreatedAfter is not null)
        {
            query = query.Where(c => c.CreatedAt >= filters.CreatedAfter.Value.Date);
        }

        if (filters.CreatedBefore is not null)
        {
            query = query.Where(c => c.CreatedAt < filters.CreatedBefore.Value.Date.AddDays(1));
        }

        if (filters.MinWorkExperienceYears is not null)
        {
            var minYears = filters.MinWorkExperienceYears.Value;
            query = query.Where(c => c.Applications.Any() &&
                                     c.Applications.Select(a => a.RelevantExperienceYears ?? 0).Max() >= minYears);
        }

        if (filters.MaxWorkExperienceYears is not null)
        {
            var maxYears = filters.MaxWorkExperienceYears.Value;
            query = query.Where(c => !c.Applications.Any() ||
                                     c.Applications.Select(a => a.RelevantExperienceYears ?? 0).Max() <= maxYears);
        }

        if (filters.HasSpecialtyExperience is not null)
        {
            if (filters.HasSpecialtyExperience.Value)
            {
                query = query.Where(c => c.Applications.Any(a => (a.RelevantExperienceYears ?? 0) > 0));
            }
            else
            {
                query = query.Where(c => !c.Applications.Any(a => (a.RelevantExperienceYears ?? 0) > 0));
            }
        }

        return query;
    }

    private IQueryable<Candidate> GetAllFromDatabase()
    {
        return _db.Candidates.AsQueryable();
    }

    private static string GetEducationDegreeDisplayName(EducationDegree degree)
    {
        // Resolve the localized label without depending on the Web layer.
        var member = typeof(EducationDegree).GetMember(degree.ToString()).FirstOrDefault();
        var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
        return displayAttribute?.GetName() ?? degree.ToString();
    }
}
