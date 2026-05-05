using HireMe.DomainModel.Enums;

namespace HireMe.BusinessLogic.Services;

public partial class RankingService
{
    private static string? ResolveEducationLevel(string? educationLevelFromApplication, List<string>? candidateDegrees)
    {
        // Prefer the application-supplied degree, but fall back to the candidate's strongest historical degree.
        if (!string.IsNullOrWhiteSpace(educationLevelFromApplication))
        {
            return educationLevelFromApplication.Trim();
        }

        if (candidateDegrees is null || !candidateDegrees.Any())
        {
            return null;
        }

        return candidateDegrees
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim())
            .OrderByDescending(GetEducationRank)
            .ThenByDescending(d => d)
            .FirstOrDefault();
    }

    private static int GetEducationRank(string? degree)
    {
        // Higher degree labels map to higher score weights.
        return NormalizeEducationLevel(degree) switch
        {
            "Доктор" => 5,
            "Магистър" => 4,
            "Бакалавър" => 3,
            "Професионален бакалавър" => 2,
            "Средно" => 1,
            _ => 0
        };
    }

    private static double GetEducationScore(string? educationLevel)
    {
        // Normalize text first so partial labels and spelling variants still rank consistently.
        return NormalizeEducationLevel(educationLevel) switch
        {
            "Доктор" => 1.00,
            "Магистър" => 0.90,
            "Бакалавър" => 0.75,
            "Професионален бакалавър" => 0.65,
            "Средно" => 0.50,
            _ => 0.35
        };
    }

    private static string? NormalizeEducationLevel(string? educationLevel)
    {
        // Collapse fuzzy or localized degree text into one canonical label.
        if (string.IsNullOrWhiteSpace(educationLevel))
        {
            return null;
        }

        var normalized = educationLevel.Trim().ToLowerInvariant();

        if (normalized.Contains("доктор"))
        {
            return "Доктор";
        }

        if (normalized.Contains("магист"))
        {
            return "Магистър";
        }

        if (normalized.Contains("професионален") && normalized.Contains("бакалав"))
        {
            return "Професионален бакалавър";
        }

        if (normalized.Contains("бакалав"))
        {
            return "Бакалавър";
        }

        if (normalized.Contains("средно"))
        {
            return "Средно";
        }

        return educationLevel.Trim();
    }
}
