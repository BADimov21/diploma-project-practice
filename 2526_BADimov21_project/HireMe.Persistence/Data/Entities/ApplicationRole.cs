using Microsoft.AspNetCore.Identity;

namespace HireMe.Persistence.Data.Entities;

/// <summary>
/// Represents an application role extending ASP.NET Core Identity.
/// </summary>
public class ApplicationRole : IdentityRole<int>
{
    // Additional custom properties can be added here if needed in the future
}
