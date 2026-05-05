namespace HireMe.Web.Controllers;

public partial class SkillsController
{
    private HireMe.DomainModel.DTOs.ResponseDTOs.Skills.SkillResponse? GetSkill(int skillId)
    {
        return _skillService.Get(skillId).FirstOrDefault();
    }
}
