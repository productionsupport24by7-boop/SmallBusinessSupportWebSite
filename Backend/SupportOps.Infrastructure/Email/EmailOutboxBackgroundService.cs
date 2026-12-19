
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportOps.Application.Interfaces;
using SupportOps.Infrastructure.Data;

namespace SupportOps.Infrastructure.Email;

public class EmailOutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailOutboxBackgroundService> _logger;
    private readonly IOptionsMonitor<EmailOutboxOptions> _options;

    private const int MaxRetryCount = 5;
    private const int BatchSize = 10;

    public EmailOutboxBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<EmailOutboxBackgroundService> logger, IOptionsMonitor<EmailOutboxOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email outbox worker started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var settings = _options.CurrentValue;

                if (!settings.Enabled)
                {
                    _logger.LogInformation(
                        "Email processing is disabled.");

                    await Task.Delay(
                        TimeSpan.FromSeconds(10),
                        stoppingToken);

                    continue;
                }

                try
                {
                    await ProcessPendingEmailsAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error in email outbox worker.");
                }

                await Task.Delay(TimeSpan.FromSeconds(
                    Math.Max(1, settings.PollingIntervalSeconds)), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogDebug("Email outbox worker cancellation requested.");
        }
        finally
        {
            _logger.LogInformation("Email outbox worker stopped.");
        }
    }

    private async Task ProcessPendingEmailsAsync(
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<SupportOpsDbContext>();

        var emailSender = scope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        var pendingEmails = await dbContext.EmailOutbox
            .Where(x => x.Status == "Pending"
                     && x.RetryCount < MaxRetryCount)
            .OrderBy(x => x.CreatedOn)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var email in pendingEmails)
        {
            try
            {
                await emailSender.SendAsync(
                    email.ToEmail,
                    email.Subject,
                    email.Body,
                    cancellationToken);

                email.Status = "Sent";
                email.SentOn = DateTime.UtcNow;
                email.ErrorMessage = null;

                _logger.LogInformation(
                    "Email {EmailId} was sent successfully.",
                    email.Id);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                email.RetryCount++;
                email.ErrorMessage = $"Delivery attempt failed: {ex.GetType().Name}";

                email.Status = email.RetryCount >= MaxRetryCount
                    ? "Failed"
                    : "Pending";

                _logger.LogError(
                    "Failed to send email {EmailId}. Attempt {Attempt} of {MaxAttempts}. Error type: {ErrorType}",
                    email.Id,
                    email.RetryCount,
                    MaxRetryCount,
                    ex.GetType().Name);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
