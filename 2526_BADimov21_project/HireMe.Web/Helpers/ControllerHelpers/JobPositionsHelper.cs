using System.Globalization;
using System.Security.Claims;
using HireMe.Web.Models.ViewModels;

namespace HireMe.Web.Controllers;

public partial class JobPositionsController
{
    private static decimal ParseWeight(List<string>? weights, int index)
    {
        // Hidden form fields can send culture-specific decimals, so accept both current and invariant formats.
        if (weights is null || index >= weights.Count)
        {
            return 0.5m;
        }

        var raw = weights[index];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return 0.5m;
        }

        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out var currentCultureValue))
        {
            return currentCultureValue;
        }

        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariantValue))
        {
            return invariantValue;
        }

        // Support both comma and dot decimal separators from client-side hidden fields.
        var normalized = raw.Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var normalizedValue)
            ? normalizedValue
            : 0.5m;
    }

    // Helper method to check if current user is the creator of a job position
    private bool IsJobPositionCreator(int jobPositionId)
    {
        // Only the creator should be allowed to edit or archive a job position.
        var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(currentUserIdClaim) || !int.TryParse(currentUserIdClaim, out int currentUserId))
        {
            return false;
        }

        var jobPosition = GetJobPosition(jobPositionId);
        return jobPosition is not null && jobPosition.CreatedBy == currentUserId;
    }

    private HireMe.DomainModel.DTOs.ResponseDTOs.JobPositions.JobPositionResponse? GetJobPosition(int jobPositionId)
    {
        return _jobPositionService.Get(jobPositionId).FirstOrDefault();
    }

    private void PopulateApplyModelFromJobPosition(JobPositionApplyViewModel model)
    {
        // Pre-fill the application form so the user sees the exact position context.
        var jobPosition = GetJobPosition(model.JobPositionId);
        if (jobPosition is null)
        {
            return;
        }

        model.JobPositionTitle = jobPosition.Title;
        model.JobPositionDescription = jobPosition.Description;
        model.RequiredSkills = jobPosition.RequiredSkills?.Select(s => s.SkillName).ToList() ?? new();
    }
}
