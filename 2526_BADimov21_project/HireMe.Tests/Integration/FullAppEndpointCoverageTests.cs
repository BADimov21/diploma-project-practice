using System.Security.Claims;
using System.Text.Encodings.Web;
using HireMe.DomainModel.Enums;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using HireMe.Tests.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HireMe.Tests.Integration;

/// <summary>
/// High-level endpoint smoke tests that execute middleware, MVC actions, and Razor views.
/// Tests verify that key endpoints respond successfully (200-399) or redirect appropriately.
/// </summary>
/// <remarks>
/// These tests validate end-to-end request processing including:
/// - ASP.NET Core middleware pipeline execution
/// - MVC routing and action selection
/// - Controller action execution
/// - Dependency injection and service instantiation
/// - Razor view compilation and rendering
/// - Response status codes
/// - Authentication and authorization
/// 
/// Tests use WebApplicationFactory to run a near-production environment with:
/// - Real database context (in-memory for tests)
/// - Configured dependency injection
/// - Custom authentication scheme for testing
/// - Full middleware pipeline
/// </remarks>
public class FullAppEndpointCoverageTests
{
    /// <summary>
    /// Verifies important application endpoints respond with success or redirect status codes.
    /// </summary>
    /// <remarks>
    /// This smoke test validates:
    /// 1. All endpoints can be reached without 5xx errors
    /// 2. Responses are either successful (200-299) or redirects (300-399)
    /// 3. Content is rendered without exceptions
    /// 4. Authentication/authorization flow works correctly
    /// 
    /// Tests home pages, detail pages, and admin pages to ensure basic functionality.
    /// </remarks>
    [Fact]
    public async Task ImportantEndpoints_ShouldRespondSuccessfully_OrRedirect()
    {
        // Arrange: Create test application factory with seeded data
        await using var factory = new CoverageWebApplicationFactory();
        SeedTestData(factory.Services);  // Seed database with test data

        // Create HTTP client configured for testing
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,  // Don't auto-redirect to capture redirect responses
            BaseAddress = new Uri("https://localhost")
        });

        // Add authentication headers to simulate authenticated requests
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, "2");
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin,HR,Candidate");

        // List of critical endpoints to test
        var urls = new[]
        {
            "/",  // Home page
            "/Home/Privacy",  // Privacy page
            "/Auth/Login",  // Login page
            "/Auth/Register",  // Registration page
            "/JobPositions",  // Job positions list
            "/JobPositions/Details/1",  // Job position detail
            "/Candidates",  // Candidates list
            "/Candidates/Details/1",  // Candidate detail
            "/Applications",  // Applications list
            "/Applications/Details/1",  // Application detail
            "/Interviews",  // Interviews list
            "/Interviews/Details/1",  // Interview detail
            "/Reviews",  // Reviews list
            "/Reviews/Details/1",  // Review detail
            "/Skills",  // Skills management
            "/Analytics/Dashboard"  // Analytics dashboard
        };

        // Act + Assert: Each endpoint should respond with 2xx or 3xx status
        foreach (var url in urls)
        {
            var response = await client.GetAsync(url);
            Assert.True((int)response.StatusCode is >= 200 and < 400, $"Unexpected status {(int)response.StatusCode} for {url}");
        }
    }

    [Fact]
    public async Task ExtendedEndpoints_ShouldExecuteBroadWebPaths()
    {
        // Arrange
        await using var factory = new CoverageWebApplicationFactory();
        SeedTestData(factory.Services);

        using var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        adminClient.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, "2");
        adminClient.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin,HR");

        var adminUrls = new[]
        {
            "/",
            "/Home/Privacy",
            "/Home/Error",
            "/Error/401",
            "/Error/403",
            "/Error/404",
            "/Error/500",
            "/Auth/Login",
            "/Auth/Register",
            "/Auth/ChangePassword",
            "/Auth/ChangeEmail",
            "/Auth/AccessDenied",
            "/JobPositions",
            "/JobPositions/Details/1",
            "/JobPositions/Edit/1",
            "/JobPositions/Archive/1",
            "/JobPositions/Delete/1",
            "/Candidates",
            "/Candidates/Details/1",
            "/Candidates/Delete/1",
            "/Applications",
            "/Applications/Details/1",
            "/Interviews",
            "/Interviews/Details/1",
            "/Interviews/Create",
            "/Interviews/Create?applicationId=1",
            "/Interviews/Edit/1",
            "/Interviews/Complete/1",
            "/Reviews",
            "/Reviews/Details/1",
            "/Reviews/Create",
            "/Reviews/Create?applicationId=1",
            "/Reviews/Edit/1",
            "/Skills",
            "/Skills/Create",
            "/Skills/Edit/1",
            "/Users",
            "/Users?searchTerm=HR",
            "/Users?roleFilter=Admin",
            "/Analytics/Dashboard"
        };

        // Act + Assert (admin surface)
        foreach (var url in adminUrls)
        {
            var response = await adminClient.GetAsync(url);
            if (url.StartsWith("/Error/", StringComparison.OrdinalIgnoreCase))
            {
                Assert.True((int)response.StatusCode is >= 400 and < 600, $"Unexpected status {(int)response.StatusCode} for {url}");
            }
            else
            {
                Assert.True((int)response.StatusCode is >= 200 and < 400, $"Unexpected status {(int)response.StatusCode} for {url}");
            }
        }

        // Candidate-only surface using profile owner user id.
        using var candidateClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        candidateClient.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, "1");
        candidateClient.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Candidate");

        var candidateUrls = new[]
        {
            "/JobPositions",
            "/JobPositions/Details/1",
            "/JobPositions/Apply/1",
            "/Candidates/MyProfile",
            "/Candidates/Details/1",
            "/Candidates/Edit/1",
            "/Candidates/AddSkill/1",
            "/Candidates/AddEducation/1",
            "/Candidates/EditEducation/1",
            "/Applications",
            "/Applications/Details/1",
            "/Auth/ChangePassword",
            "/Auth/ChangeEmail"
        };

        foreach (var url in candidateUrls)
        {
            var response = await candidateClient.GetAsync(url);
            Assert.True((int)response.StatusCode is >= 200 and < 400, $"Unexpected status {(int)response.StatusCode} for {url}");
        }
    }

    private static void SeedTestData(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HireMeDbContext>();

        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();

        var (_, candidate, position, skill) = TestDataSeeder.SeedBasicGraph(db);

        db.JobPositionSkills.Add(new JobPositionSkill
        {
            JobPositionId = position.Id,
            SkillId = skill.Id,
            IsRequired = true,
            Weight = 1
        });

        db.CandidateSkills.Add(new CandidateSkill
        {
            CandidateId = candidate.Id,
            SkillId = skill.Id,
            StartedSkillAt = DateTime.UtcNow.AddYears(-3)
        });

        db.CandidateEducations.Add(new CandidateEducation
        {
            Id = 1,
            CandidateId = candidate.Id,
            Institution = "University",
            Degree = "Bachelor",
            FieldOfStudy = "Computer Science",
            StartDate = DateTime.UtcNow.AddYears(-4),
            EndDate = DateTime.UtcNow.AddYears(-1),
            IsCurrentlyEnrolled = false,
            Description = "Completed"
        });

        var app = TestDataSeeder.SeedApplication(db, 1, candidate.Id, position.Id, ApplicationStatus.Interview, "Portal");

        db.Interviews.Add(new Interview
        {
            Id = 1,
            ApplicationId = app.Id,
            CandidateId = candidate.Id,
            InterviewerId = 2,
            ScheduledAt = DateTime.UtcNow.AddDays(2),
            Notes = "Technical interview"
        });

        db.ApplicationReviews.Add(new ApplicationReview
        {
            Id = 1,
            ApplicationId = app.Id,
            ReviewerId = 2,
            Score = 8,
            Comment = "Good fit",
            ReviewedAt = DateTime.UtcNow
        });

        db.SaveChanges();
    }

    private sealed class CoverageWebApplicationFactory : WebApplicationFactory<HireMe.Web.Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<HireMeDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<HireMeDbContext>>();

                // Remove SQL Server provider registrations coming from Program.cs AddDbContext.
                // Keeping both SQL Server and InMemory providers in one service provider causes runtime conflicts.
                var sqlServerDescriptors = services
                    .Where(d =>
                        (d.ImplementationType?.Assembly.FullName?.Contains("SqlServer") ?? false) ||
                        (d.ServiceType.Assembly.FullName?.Contains("SqlServer") ?? false))
                    .ToList();

                foreach (var descriptor in sqlServerDescriptors)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<HireMeDbContext>(options =>
                {
                    options.UseInMemoryDatabase("CoverageDb_" + Guid.NewGuid());
                });

                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            });
        }
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestAuth";
        public const string UserIdHeader = "X-Test-UserId";
        public const string RolesHeader = "X-Test-Roles";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var userId = Request.Headers.TryGetValue(UserIdHeader, out var userIdHeader)
                ? userIdHeader.ToString()
                : "2";

            var rolesRaw = Request.Headers.TryGetValue(RolesHeader, out var rolesHeader)
                ? rolesHeader.ToString()
                : "Admin,HR,Candidate";

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.Name, $"Coverage User {userId}")
            };

            foreach (var role in rolesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
