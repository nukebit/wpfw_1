using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Repositories;
using PortfolioApi.Security;
using PortfolioApi.Services;

var assignRole = args.FirstOrDefault() == "--assign-role";
var initializeDatabase = args is ["--initialize-database"];
var builder = WebApplication.CreateBuilder(assignRole || initializeDatabase ? [] : args);

// Load this computer's database settings without putting its password in Git.
if (builder.Environment.IsDevelopment())
{
    builder.Configuration
        .AddJsonFile("appsettings.Local.json", optional: true)
        .AddEnvironmentVariables();
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-Token";
    options.Cookie.Name = "Portfolio.Csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

// Connect EF Core to the SQL Server database configured in appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("PortfolioDatabase")
    ?? throw new InvalidOperationException("Connection string 'PortfolioDatabase' is missing.");
if (builder.Configuration["PortfolioDatabasePassword"] is { Length: > 0 } password)
{
    connectionString = new SqlConnectionStringBuilder(connectionString) { Password = password }.ConnectionString;
}

builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<PortfolioDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Portfolio.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // API clients need status codes rather than redirects to HTML account pages.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(PortfolioRoles.CanEditPortfolio, policy =>
        policy.RequireRole(PortfolioRoles.Editor, PortfolioRoles.Admin));

// Create the repositories and services through dependency injection for each request.
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IBlogPostRepository, BlogPostRepository>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IBlogPostService, BlogPostService>();

var app = builder.Build();

if (assignRole)
{
    Environment.ExitCode = await LocalRoleAssignment.RunAsync(app, args);
    await app.DisposeAsync();
    return;
}

if (initializeDatabase || app.Environment.IsDevelopment())
{
    // Apply migrations and add example data if the tables are empty.
    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();
    await DbInitializer.InitializeAsync(context);
    if (app.Environment.IsDevelopment())
    {
        await DevelopmentAdmin.InitializeAsync(app.Configuration.GetSection("DevelopmentAdmin"), scope.ServiceProvider, context);
    }
}

if (initializeDatabase)
{
    await app.DisposeAsync();
    return;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Only enable this for an API with private ingress behind an HTTPS-only frontend.
if (app.Configuration.GetValue<bool>("Portfolio:HttpsBehindProxy"))
{
    app.Use((context, next) =>
    {
        context.Request.Scheme = Uri.UriSchemeHttps;
        return next(context);
    });
}

// Match incoming requests to the routes defined in the controllers.
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) &&
        !HttpMethods.IsOptions(method) && !HttpMethods.IsTrace(method) &&
        context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(context))
        {
            await Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "The request could not be verified. Reload the page and try again.").ExecuteAsync(context);
            return;
        }
    }

    await next(context);
});

app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
    Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));
app.MapControllers();
app.Run();

// Expose the entry point to the HTTP integration tests.
public partial class Program { }
