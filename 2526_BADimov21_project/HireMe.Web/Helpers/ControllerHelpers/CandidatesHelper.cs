using System.IO.Compression;
using System.Security.Claims;
using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.ResponseDTOs.Candidates;
using HireMe.DomainModel.Filters;
using HireMe.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace HireMe.Web.Controllers;

public partial class CandidatesController
{
    // Helper method to check if current user is the owner of the candidate profile
    private bool IsProfileOwner(int candidateId)
    {
        // Candidate-specific operations are restricted to the profile owner.
        var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(currentUserIdClaim) || !int.TryParse(currentUserIdClaim, out int currentUserId))
        {
            return false;
        }

        var candidate = GetCandidate(candidateId);
        return candidate is not null && candidate.UserId == currentUserId;
    }

    private CandidateResponse? GetCandidate(int candidateId)
    {
        return _candidateService.Get(candidateId).FirstOrDefault();
    }

    private void PopulateCandidateViewBag(int candidateId)
    {
        ViewBag.CandidateId = candidateId;

        var candidate = GetCandidate(candidateId);
        if (candidate is not null)
        {
            ViewBag.CandidateName = candidate.FullName;
        }
    }

    private static void PopulateCandidateEditViewModel(CandidateEditViewModel model, CandidateResponse candidate)
    {
        model.FullName = candidate.FullName;
        model.Email = candidate.Email;
        model.Skills = candidate.Skills?.Select(s => new CandidateSkillViewModel
        {
            SkillId = s.SkillId,
            SkillName = s.SkillName,
            StartedSkillAt = s.StartedSkillAt,
            YearsOfExperience = s.YearsOfExperience
        }).ToList() ?? new List<CandidateSkillViewModel>();
        model.HasCV = candidate.HasCV;
        model.CVFileName = candidate.CVFileName;
    }

    private List<int> GetHrCandidateIds(int currentUserId)
    {
        // HR visibility is derived from their job positions, then expanded to the matching candidates.
        var hrJobPositions = _jobPositionService.GetAll(new BaseFilter<JobPositionFilter>
        {
            Filter = new JobPositionFilter { CreatedBy = currentUserId }
        }).Select(jp => jp.Id).ToList();

        if (!hrJobPositions.Any())
        {
            return new List<int>();
        }

        var applications = _applicationService.GetAll(new BaseFilter<ApplicationFilter>())
            .Where(a => hrJobPositions.Contains(a.JobPositionId))
            .ToList();

        return applications.Select(a => a.CandidateId).Distinct().ToList();
    }

    private IActionResult RespondForBulkDownloadError(string message)
    {
        if (IsAjaxRequest())
        {
            return BadRequest(new { message });
        }

        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    private bool IsAjaxRequest()
    {
        return string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildCandidateCvArchiveEntryName(string candidateName, int candidateId, string? cvFileName)
    {
        // Keep exported filenames stable and filesystem-safe.
        var sanitizedName = SanitizeFileName(candidateName);
        var fileExtension = string.IsNullOrWhiteSpace(cvFileName) ? ".pdf" : Path.GetExtension(cvFileName);
        if (string.IsNullOrWhiteSpace(fileExtension))
        {
            fileExtension = ".pdf";
        }

        return $"{sanitizedName}_{candidateId}{fileExtension}";
    }

    private static string SanitizeFileName(string value)
    {
        var sanitized = new string(value.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch).ToArray());
        sanitized = sanitized.Replace(' ', '_');
        sanitized = sanitized.Trim('_');

        return string.IsNullOrWhiteSpace(sanitized) ? "candidate" : sanitized;
    }
}
