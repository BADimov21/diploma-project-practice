namespace HireMe.DomainModel.Enums;

/// <summary>
/// Represents the role of a user in the HireMe system with different access levels.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// System administrator with full access to all features
    /// </summary>
    Admin,
    
    /// <summary>
    /// HR Recruiter who manages job postings and recruitment processes
    /// </summary>
    Recruiter,
    
    /// <summary>
    /// Hiring managers who review candidates and participate in interviews
    /// </summary>
    Manager,
    
    /// <summary>
    /// Job candidate who can apply for positions and view their applications
    /// </summary>
    Candidate
}
