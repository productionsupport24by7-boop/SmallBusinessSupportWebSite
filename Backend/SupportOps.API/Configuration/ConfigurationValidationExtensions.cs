using SupportOps.Application.Security;
using SupportOps.Infrastructure.Email;

namespace SupportOps.API.Configuration;

public static class ConfigurationValidationExtensions
{
    public static IServiceCollection AddSupportOpsConfigurationValidation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configuration value 'ConnectionStrings:DefaultConnection' is required.");
        }

        var frontendBaseUrl = configuration["Frontend:BaseUrl"];
        if (!Uri.TryCreate(frontendBaseUrl, UriKind.Absolute, out var frontendUri) ||
            (frontendUri.Scheme != Uri.UriSchemeHttps &&
             !(frontendUri.Scheme == Uri.UriSchemeHttp && frontendUri.IsLoopback)))
        {
            throw new InvalidOperationException(
                "Configuration value 'Frontend:BaseUrl' must be an absolute HTTPS URL (HTTP is allowed for localhost development).");
        }

        services
            .AddOptions<JwtSettings>()
            .Bind(configuration.GetSection("Jwt"))
            .Validate(settings =>
                    !string.IsNullOrWhiteSpace(settings.Key) &&
                    settings.Key.Length >= 32,
                "Jwt:Key must contain at least 32 characters.")
            .Validate(settings =>
                    !string.IsNullOrWhiteSpace(settings.Issuer),
                "Jwt:Issuer is required.")
            .Validate(settings =>
                    !string.IsNullOrWhiteSpace(settings.Audience),
                "Jwt:Audience is required.")
            .Validate(settings =>
                    settings.ExpiryMinutes is > 0 and <= 1440,
                "Jwt:ExpiryMinutes must be between 1 and 1440.")
            .ValidateOnStart();

        var smtpSection = configuration.GetSection("SmtpSettings");
        services
            .AddOptions<SmtpSettings>()
            .Bind(smtpSection)
            .Validate(settings =>
                    string.IsNullOrWhiteSpace(settings.Host) ||
                    (!string.IsNullOrWhiteSpace(settings.FromEmail) &&
                     settings.Port is > 0 and <= 65535),
                "SmtpSettings:Host, SmtpSettings:Port, and SmtpSettings:FromEmail must be valid when SMTP is configured.")
            .ValidateOnStart();

        return services;
    }
}
