namespace HireMe.DomainModel.Enums;

/// <summary>
/// Types of notifications in the system
/// </summary>
public enum NotificationType
{
    /// <summary>
    /// New job application received
    /// </summary>
    NewApplication,
    
    /// <summary>
    /// Application status changed
    /// </summary>
    ApplicationStatusChanged,
    
    /// <summary>
    /// Interview scheduled
    /// </summary>
    InterviewScheduled,
    
    /// <summary>
    /// Interview reminder (1 day before)
    /// </summary>
    InterviewReminder,
    
    /// <summary>
    /// Application reviewed
    /// </summary>
    ApplicationReviewed,
    
    /// <summary>
    /// New job position posted
    /// </summary>
    NewJobPosition,
    
    /// <summary>
    /// Job position closed
    /// </summary>
    JobPositionClosed,
    
    /// <summary>
    /// General system notification
    /// </summary>
    System
}
