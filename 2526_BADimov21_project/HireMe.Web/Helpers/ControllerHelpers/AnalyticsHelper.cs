namespace HireMe.Web.Controllers;

public partial class AnalyticsController
{
    // Helper: Get badge class for application status
    private string GetStatusBadgeClass(string status)
    {
        return status switch
        {
            "Applied" => "bg-info",
            "Screening" => "bg-primary",
            "Interview" => "bg-warning",
            "TechnicalTest" => "bg-secondary",
            "Offer" => "bg-success",
            "Hired" => "bg-success",
            "Rejected" => "bg-danger",
            _ => "bg-secondary"
        };
    }

    // Helper: Translate application status to Bulgarian
    private static string TranslateApplicationStatus(string status)
    {
        return status switch
        {
            "Applied" => "Подаден",
            "Screening" => "Преглед",
            "Interview" => "Интервю",
            "TechnicalTest" => "Технически тест",
            "Offer" => "Оферта",
            "Hired" => "Нает",
            "Rejected" => "Неодобрен",
            _ => status
        };
    }

    // Helper: Translate known application source labels to Bulgarian for analytics UI.
    private static string TranslateSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return "Непосочен източник";
        }

        return source.Trim() switch
        {
            "CareerSite" => "Сайт на компанията",
            "Referral" => "Препоръка",
            "SocialMedia" => "Социални мрежи",
            "CareerFair" => "Кариерен форум",
            "Web Application" => "Уеб приложение",
            "Уеб приложение" => "Уеб приложение",
            "Сайт на компанията" => "Сайт на компанията",
            "LinkedIn" => "LinkedIn",
            "Jobs.bg" => "Jobs.bg",
            "Препоръка" => "Препоръка",
            "Социални мрежи" => "Социални мрежи",
            "Кариерен форум" => "Кариерен форум",
            "Друго" => "Друго",
            _ => source
        };
    }

    // Helper: Get sort order for application status
    private static int GetStatusSortOrder(string status)
    {
        return status switch
        {
            "Applied" => 1,
            "Screening" => 2,
            "Interview" => 3,
            "TechnicalTest" => 4,
            "Offer" => 5,
            "Hired" => 6,
            "Rejected" => 7,
            _ => 99
        };
    }
}
