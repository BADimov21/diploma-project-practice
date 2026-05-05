using System.Globalization;
using HireMe.BusinessLogic.Services;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using HireMe.Web.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHireMeAppServices(this IServiceCollection services)
    {
        // Keep startup composition in one place so Program stays minimal.
        services
            .AddHireMeDatabase()
            .AddHireMeIdentity()
            .AddHireMeBusinessServices()
            .AddHireMePresentation()
            .AddHireMeLocalization()
            .AddHireMeSession();

        return services;
    }

    private static IServiceCollection AddHireMeDatabase(this IServiceCollection services)
    {
        // Prefer an environment-provided connection string, but keep a local SQL Server fallback for development.
        services.AddDbContext<HireMeDbContext>(options =>
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionString")
                                   ?? @"Server=.\SQLEXPRESS;Database=HireMe;Trusted_Connection=True;TrustServerCertificate=True;";
            options.UseSqlServer(connectionString);
        });

        return services;
    }

    private static IServiceCollection AddHireMeIdentity(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;

            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<HireMeDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Auth/Login";
            options.LogoutPath = "/Auth/Logout";
            options.AccessDeniedPath = "/Auth/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(24);
            options.SlidingExpiration = true;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });

        return services;
    }

    private static IServiceCollection AddHireMeBusinessServices(this IServiceCollection services)
    {
        // Register the service layer against its contracts.
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<IJobPositionService, JobPositionService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IInterviewService, InterviewService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IRankingService, RankingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddHttpContextAccessor();
        return services;
    }

    private static IServiceCollection AddHireMePresentation(this IServiceCollection services)
    {
        // Presentation concerns: MVC, SignalR, and the custom user-id provider for hub targeting.
        services.AddControllersWithViews();
        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, NameIdentifierUserIdProvider>();
        return services;
    }

    private static IServiceCollection AddHireMeLocalization(this IServiceCollection services)
    {
        // Keep Bulgarian date formatting consistent across the app.
        var bgCulture = (CultureInfo)CultureInfo.GetCultureInfo("bg-BG").Clone();
        bgCulture.DateTimeFormat.ShortDatePattern = "dd-MM-yyyy";
        bgCulture.DateTimeFormat.DateSeparator = "-";
        bgCulture.DateTimeFormat.LongDatePattern = "dd-MM-yyyy";

        services.Configure<RequestLocalizationOptions>(options =>
        {
            var supportedCultures = new[] { bgCulture };
            options.DefaultRequestCulture = new RequestCulture(bgCulture);
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
        });

        return services;
    }

    private static IServiceCollection AddHireMeSession(this IServiceCollection services)
    {
        // Session is used for short-lived UI state, not long-term persistence.
        services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromMinutes(30);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });

        return services;
    }
}