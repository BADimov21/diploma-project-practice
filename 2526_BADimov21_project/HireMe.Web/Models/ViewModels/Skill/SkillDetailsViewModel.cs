using System.ComponentModel.DataAnnotations;

namespace HireMe.Web.Models.ViewModels;

public class SkillDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public int CandidatesCount { get; set; }
    public int PositionsCount { get; set; }

    public List<SkillRelatedCandidateViewModel> RelatedCandidates { get; set; } = new();
    public List<SkillRelatedPositionViewModel> RelatedPositions { get; set; } = new();
}

public class SkillRelatedCandidateViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool HasCV { get; set; }
}

public class SkillRelatedPositionViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}