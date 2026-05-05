using HireMe.Persistence.Seeders;
using HireMe.Web.Hubs;

namespace HireMe.Web.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication UseHireMePipeline(this WebApplication app)
    {
        // Split development and production error handling so the pipeline stays readable.
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/Error/{0}");
        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRequestLocalization();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSession();

        // Centralize the default MVC route and the notification hub mapping.
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapHub<NotificationHub>("/hubs/notifications");
        return app;
    }

    public static WebApplication SeedHireMeRoles(this WebApplication app)
    {
        // Seed roles once at startup so authorization checks have stable data.
        using var scope = app.Services.CreateScope();
        SeedRoles.SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();
        return app;
    }
}