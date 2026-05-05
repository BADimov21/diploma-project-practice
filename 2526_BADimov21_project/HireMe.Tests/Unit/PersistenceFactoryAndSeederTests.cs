using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using HireMe.Persistence.Seeders;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace HireMe.Tests.Unit;

/// <summary>
/// Coverage tests for persistence factory and role seeding logic.
/// </summary>
[Collection("EnvironmentDependentTests")]
public class PersistenceFactoryAndSeederTests
{
    [Fact]
    public void HireMeDbContext_DefaultConstructor_ShouldConfigureSqlServerProvider()
    {
        // Arrange
        var original = Environment.GetEnvironmentVariable("ConnectionString");
        Environment.SetEnvironmentVariable(
            "ConnectionString",
            "Server=(localdb)\\MSSQLLocalDB;Database=HireMe_DefaultCtor;Trusted_Connection=True;TrustServerCertificate=True;");

        try
        {
            // Act
            using var db = new HireMeDbContext();

            // Assert
            Assert.Contains("SqlServer", db.Database.ProviderName, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionString", original);
        }
    }

    [Fact]
    public void HireMeDbContextFactory_ShouldThrow_WhenConnectionStringMissing()
    {
        // Arrange
        var original = Environment.GetEnvironmentVariable("ConnectionString");
        var originalCurrentDirectory = Directory.GetCurrentDirectory();
        var isolatedDirectory = Path.Combine(Path.GetTempPath(), $"hireme-factory-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(isolatedDirectory);
        Directory.SetCurrentDirectory(isolatedDirectory);

        Environment.SetEnvironmentVariable("ConnectionString", string.Empty);
        var factory = new HireMeDbContextFactory();

        try
        {
            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateDbContext(Array.Empty<string>()));

            // Assert
            Assert.Contains("Connection string not found", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionString", original);
            Directory.SetCurrentDirectory(originalCurrentDirectory);

            if (Directory.Exists(isolatedDirectory))
            {
                Directory.Delete(isolatedDirectory, true);
            }
        }
    }

    [Fact]
    public void HireMeDbContextFactory_ShouldCreateContext_WhenConnectionStringProvided()
    {
        // Arrange
        var original = Environment.GetEnvironmentVariable("ConnectionString");
        Environment.SetEnvironmentVariable(
            "ConnectionString",
            "Server=(localdb)\\MSSQLLocalDB;Database=HireMe_TestFactory;Trusted_Connection=True;TrustServerCertificate=True;");

        var factory = new HireMeDbContextFactory();

        try
        {
            // Act
            using var db = factory.CreateDbContext(Array.Empty<string>());

            // Assert
            Assert.NotNull(db);
            Assert.Contains("SqlServer", db.Database.ProviderName, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionString", original);
        }
    }

    [Fact]
    public async Task SeedRoles_ShouldCreateOnlyMissingRoles()
    {
        // Arrange
        var roleManager = MockIdentityFactory.CreateRoleManagerMock();

        roleManager.Setup(m => m.RoleExistsAsync("Admin")).ReturnsAsync(true);
        roleManager.Setup(m => m.RoleExistsAsync("HR")).ReturnsAsync(false);
        roleManager.Setup(m => m.RoleExistsAsync("Candidate")).ReturnsAsync(false);
        roleManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationRole>())).ReturnsAsync(IdentityResult.Success);

        var services = new ServiceCollection();
        services.AddSingleton(roleManager.Object);
        var provider = services.BuildServiceProvider();

        // Act
        await SeedRoles.SeedAsync(provider);

        // Assert
        roleManager.Verify(m => m.RoleExistsAsync("Admin"), Times.Once);
        roleManager.Verify(m => m.RoleExistsAsync("HR"), Times.Once);
        roleManager.Verify(m => m.RoleExistsAsync("Candidate"), Times.Once);
        roleManager.Verify(
            m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == "HR")),
            Times.Once);
        roleManager.Verify(
            m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == "Candidate")),
            Times.Once);
        roleManager.Verify(
            m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == "Admin")),
            Times.Never);
    }
}
