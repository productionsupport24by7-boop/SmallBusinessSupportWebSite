
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SupportOps.API.Configuration;
using SupportOps.API.Models;
using SupportOps.Application.Interfaces;
using SupportOps.Application.Security;
using SupportOps.Application.Services;
using SupportOps.Infrastructure.AI;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.DependencyInjection;
using SupportOps.Infrastructure.Email;
using SupportOps.Infrastructure.Identity;
using SupportOps.Infrastructure.Repositories;
using SupportOps.Infrastructure.Security;
using SupportOps.Infrastructure.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using SupportOps.API.Middleware;
using SupportOps.API.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;


//create a builder for the web application
var builder = WebApplication.CreateBuilder(args);

Console.WriteLine(
    args.Length > 0 ? $"Command-line arguments: {string.Join(", ", args)}" : "No command-line arguments provided.");
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

//add services to builder like controllers,dbcontext swagger, dependency injection and CORS configuration
builder.Services.AddInfrastructure(builder.Configuration);
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSupportOpsConfigurationValidation(builder.Configuration);
}
builder.Services.AddProblemDetails();
builder.Services
    .AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");
var ticketAttachmentPath = builder.Configuration["TicketAttachments:LocalPath"];
builder.Services.AddScoped<ITicketAttachmentStorage>(_ =>
    new LocalTicketAttachmentStorage(
        string.IsNullOrWhiteSpace(ticketAttachmentPath)
            ? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "TicketAttachments")
            : Path.IsPathRooted(ticketAttachmentPath)
                ? ticketAttachmentPath
                : Path.Combine(builder.Environment.ContentRootPath, ticketAttachmentPath),
        builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot")));
builder.Services.AddControllers();

builder.Services.AddSwaggerConfiguration();
builder.Services.AddCorsConfiguration();


//manage identity and authentication
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole<int>>()
    .AddEntityFrameworkStores<SupportOpsDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
// Authentication
//removing below user repository service registrations 
// builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<ICustomerInvitationAcceptanceService, CustomerInvitationAcceptanceService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<ITicketRepository, TicketRepository>();

builder.Services.AddScoped<IEmailNotificationService, EmailNotificationService>();

builder.Services.AddScoped<IEmailTemplateRepository, EmailTemplateRepository>();

builder.Services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();

builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));

builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

builder.Services.AddHostedService<EmailOutboxBackgroundService>();
builder.Services.AddScoped<ISupportAgentService, SupportAgentService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<ISupportAgentService, SupportAgentService>();
builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.AddScoped<ICurrentOrganizationContext, CurrentOrganizationContext>();

builder.Services.AddScoped<IAIService, OllamaAIService>();
builder.Services.AddHttpClient<IAIService, OllamaAIService>();
builder.Services.AddHttpClient<IAIAgentOrchestrator, SupportOpsAIAgentService>();

builder.Services.Configure<EmailOutboxOptions>( builder.Configuration.GetSection(  EmailOutboxOptions.SectionName));


var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()!;

if (!builder.Environment.IsEnvironment("Testing") &&
    (jwtSettings is null ||
     string.IsNullOrWhiteSpace(jwtSettings.Key) ||
     jwtSettings.Key.Length < 32))
{
    throw new InvalidOperationException(
        "Jwt:Key is required and must contain at least 32 characters.");
}


builder.Services.AddSingleton(jwtSettings);

// he JwtTokenGenerator can remain a singleton because UserManager<ApplicationUser> is scoped and cannot be injected into a singleton.
// Important correction: Change its registration to: This is necessary because the new token generator depends on the scoped UserManager<ApplicationUser>.

// builder.Services.AddScoped<JwtTokenGenerator>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();


builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();
                var userIdValue = context.Principal?.FindFirstValue(
                    ClaimTypes.NameIdentifier);
                var tokenStamp = context.Principal?.FindFirstValue("security_stamp");

                if (!int.TryParse(userIdValue, out var userId) ||
                    string.IsNullOrWhiteSpace(tokenStamp))
                {
                    context.Fail("Invalid security claims.");
                    return;
                }

                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user is null ||
                    !user.IsActive ||
                    !string.Equals(
                        await userManager.GetSecurityStampAsync(user),
                        tokenStamp,
                        StringComparison.Ordinal))
                {
                    context.Fail("Session has been revoked.");
                }
            }
        };
    });



builder.Services.AddSupportOpsAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});



var app = builder.Build();
app.UseSwaggerConfiguration();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
//app.UseHttpsRedirection();
app.UseCors("Angular");
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<OrganizationScopeMiddleware>();
app.UseAuthorization();
//app.MapSwagger();
app.MapControllers();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

if (!app.Environment.IsEnvironment("Testing"))
{
    // This will seed the database with initial data if it is empty.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole<int>>>();

    await DbSeeder.SeedAsync(db, userManager, roleManager);
}

await app.RunAsync();

public partial class Program { }

namespace SupportOps.API.Models
{
    record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
    {
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    }
}

