using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SupportOps.Infrastructure.Email;

namespace SupportOps.Tests;

public sealed class EmailOutboxBackgroundServiceTests
{
    [Fact]
    public async Task StopDuringDisabledPollingCompletesWorkerGracefully()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var worker = new EmailOutboxBackgroundService(
            services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<EmailOutboxBackgroundService>.Instance,
            new StaticOptionsMonitor(new EmailOutboxOptions { Enabled = false }));

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        Assert.NotNull(worker.ExecuteTask);
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }

    private sealed class StaticOptionsMonitor(EmailOutboxOptions value)
        : IOptionsMonitor<EmailOutboxOptions>
    {
        public EmailOutboxOptions CurrentValue => value;

        public EmailOutboxOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<EmailOutboxOptions, string?> listener) => null;
    }
}
