using HireMe.Persistence.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace HireMe.Persistence.Seeders;

/// <summary>
/// Seeder class for creating default roles (Admin, HR, Candidate) in the system.
/// Called during application startup to ensure required roles exist.
/// </summary>
public class SeedRoles
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        
        var roles = new[] { "Admin", "HR", "Candidate", "RecruiterAssistant" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new ApplicationRole { Name = role });
            }
        }
    }
}
