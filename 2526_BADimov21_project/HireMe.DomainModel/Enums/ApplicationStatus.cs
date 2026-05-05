namespace HireMe.DomainModel.Enums;

/// <summary>
/// Represents the current status of a job application in the recruitment process.
/// Follows the workflow: Applied → Screening → Interview → Test → Offer → Hired/Rejected
/// </summary>
public enum ApplicationStatus
{
    /// <summary>
    /// Initial status when candidate submits application
    /// </summary>
    Applied,
    
    /// <summary>
    /// Application is being reviewed by HR
    /// </summary>
    Screening,
    
    /// <summary>
    /// Candidate is scheduled for or in interview process
    /// </summary>
    Interview,
    
    /// <summary>
    /// Candidate is taking technical or other assessment tests
    /// </summary>
    TechnicalTest,
    
    /// <summary>
    /// Job offer has been extended to candidate
    /// </summary>
    Offer,
    
    /// <summary>
    /// Candidate has been hired
    /// </summary>
    Hired,
    
    /// <summary>
    /// Application has been rejected
    /// </summary>
    Rejected
}
