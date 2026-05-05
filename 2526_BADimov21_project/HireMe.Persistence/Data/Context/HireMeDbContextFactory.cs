using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HireMe.Persistence.Data.Context;

/// <summary>
/// Factory for creating HireMeDbContext instances at design time.
/// Used by EF Core tools for migrations and database updates.
/// </summary>
public class HireMeDbContextFactory : IDesignTimeDbContextFactory<HireMeDbContext>
{
    public HireMeDbContext CreateDbContext(string[] args)
    {
        var processConnectionString = Environment.GetEnvironmentVariable(
            "ConnectionString",
            EnvironmentVariableTarget.Process);

        // Try to find and load .env file from various possible locations
        var currentDir = Directory.GetCurrentDirectory();
        var possibleEnvPaths = new[]
        {
            Path.Combine(currentDir, ".env"),
            Path.Combine(currentDir, "..", ".env"),
            Path.Combine(currentDir, "..", "..", ".env"),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".env")
        };

        if (processConnectionString is null)
        {
            bool envLoaded = false;
            foreach (var envPath in possibleEnvPaths)
            {
                if (File.Exists(envPath))
                {
                    Env.Load(envPath);
                    envLoaded = true;
                    break;
                }
            }

            if (!envLoaded)
            {
                // Try loading without path (current directory)
                try
                {
                    Env.Load();
                }
                catch
                {
                    // Ignore if load fails
                }
            }
        }
        
        var optionsBuilder = new DbContextOptionsBuilder<HireMeDbContext>();
        
        // Get connection string from environment variable
        var connectionString = processConnectionString ?? Environment.GetEnvironmentVariable("ConnectionString");
        
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string not found in environment variables. " +
                $"Searched in: {string.Join(", ", possibleEnvPaths)}\n" +
                $"Current directory: {currentDir}\n" +
                "Make sure you have a .env file with ConnectionString defined.");
        }
        
        optionsBuilder.UseSqlServer(connectionString);
        
        return new HireMeDbContext(optionsBuilder.Options);
    }
}
