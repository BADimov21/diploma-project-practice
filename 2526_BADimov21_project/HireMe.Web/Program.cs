using DotNetEnv;
using HireMe.Web.Extensions;

Env.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHireMeAppServices();

var app = builder.Build();
app.UseHireMePipeline();
app.SeedHireMeRoles();
app.Run();

namespace HireMe.Web
{
	public class Program;
}