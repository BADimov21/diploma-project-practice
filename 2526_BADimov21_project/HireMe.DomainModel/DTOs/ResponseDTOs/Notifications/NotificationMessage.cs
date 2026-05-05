using HireMe.DomainModel.Enums;

namespace HireMe.DomainModel.DTOs.ResponseDTOs.Notifications;

/// <summary>
/// Simple notification message for in-app pop-up display (not persisted to database)
/// </summary>
public class NotificationMessage
{
    public NotificationType Type { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string? Link { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
